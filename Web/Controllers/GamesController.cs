using Domain.Entities.Games;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Web.DAL;
using Web.Identity.Entities;

namespace Web.Controllers;

public class GamesController : Controller
{
    private readonly WebDbContext _db;
    private readonly UserManager<WebUser> _users;

    public GamesController(WebDbContext db, UserManager<WebUser> users)
    {
        _db    = db;
        _users = users;
    }

    // GET /Games
    public async Task<IActionResult> Index(string? genre, int page = 1)
    {
        const int pageSize = 12;
        var query = _db.Games
            .Where(g => g.IsPublished)
            .OrderByDescending(g => g.CreatedAt);

        if (!string.IsNullOrWhiteSpace(genre))
            query = (IOrderedQueryable<Game>)query.Where(g => g.Genre == genre);

        var total  = await query.CountAsync();
        var games  = await query
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(g => new GameCardVm
            {
                Id          = g.Id,
                Title       = g.Title,
                AuthorName  = g.AuthorName,
                Description = g.Description,
                Genre       = g.Genre,
                PlayCount   = g.PlayCount,
                LikeCount   = g.Likes.Count,
                CreatedAt   = g.CreatedAt
            }).ToListAsync();

        ViewBag.Page       = page;
        ViewBag.TotalPages = (int)Math.Ceiling(total / (double)pageSize);
        ViewBag.Genre      = genre;
        return View(games);
    }

    // GET /Games/Play/{id}
    public async Task<IActionResult> Play(Guid id)
    {
        var game = await _db.Games
            .Include(g => g.Likes)
            .Include(g => g.Comments)
            .FirstOrDefaultAsync(g => g.Id == id && g.IsPublished);
        if (game == null) return NotFound();

        game.IncrementPlays();
        await _db.SaveChangesAsync();

        var userId = _users.GetUserId(User);
        bool liked = userId != null && game.Likes.Any(l => l.UserId.ToString() == userId);

        return View(new GamePlayVm
        {
            Id         = game.Id,
            Title      = game.Title,
            AuthorId   = game.AuthorId,
            AuthorName = game.AuthorName,
            Description= game.Description,
            GameHtml   = game.GameHtml,
            Genre      = game.Genre,
            PlayCount  = game.PlayCount,
            LikeCount  = game.Likes.Count,
            IsLiked    = liked,
            Comments   = game.Comments.OrderBy(c => c.CreatedAt).Select(c => new GameCommentVm
            {
                Id         = c.Id,
                AuthorName = c.AuthorName,
                Content    = c.Content,
                CreatedAt  = c.CreatedAt
            }).ToList()
        });
    }

    // GET /Games/Upload
    [Authorize]
    public IActionResult Upload() => View();

    // POST /Games/Upload
    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(UploadRequest req)
    {
        if (!ModelState.IsValid) return View(req);

        var user = await _users.GetUserAsync(User);
        if (user == null) return Challenge();

        var game = new Game(user.Id, user.Nick ?? user.UserName ?? "Anonymous",
            req.Title.Trim(), req.Description?.Trim() ?? "",
            req.GameHtml.Trim(), req.Genre ?? "Other", req.CoverImageUrl);

        _db.Games.Add(game);
        await _db.SaveChangesAsync();
        return RedirectToAction("Play", new { id = game.Id });
    }

    // POST /Games/Like/{id}
    [Authorize, HttpPost]
    public async Task<IActionResult> Like(Guid id)
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var existing = await _db.GameLikes
            .FirstOrDefaultAsync(l => l.GameId == id && l.UserId == user.Id);
        if (existing != null)
        {
            _db.GameLikes.Remove(existing);
            await _db.SaveChangesAsync();
            return Ok(new { liked = false, count = await _db.GameLikes.CountAsync(l => l.GameId == id) });
        }
        _db.GameLikes.Add(new GameLike(id, user.Id));
        await _db.SaveChangesAsync();
        return Ok(new { liked = true, count = await _db.GameLikes.CountAsync(l => l.GameId == id) });
    }

    // POST /Games/Comment
    [Authorize, HttpPost]
    public async Task<IActionResult> Comment([FromBody] GameCommentRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Content)) return BadRequest();
        var user = await _users.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var comment = new GameComment(req.GameId, user.Id,
            user.Nick ?? user.UserName ?? "Anonymous",
            req.Content.Trim()[..Math.Min(req.Content.Trim().Length, 1000)]);
        _db.GameComments.Add(comment);
        await _db.SaveChangesAsync();

        return Ok(new
        {
            id         = comment.Id,
            authorName = comment.AuthorName,
            content    = comment.Content,
            createdAt  = comment.CreatedAt.ToString("dd.MM.yyyy HH:mm")
        });
    }

    // ── View Models ─────────────────────────────────────────────────
    public record GameCardVm
    {
        public Guid Id { get; init; }
        public string Title { get; init; } = "";
        public string AuthorName { get; init; } = "";
        public string Description { get; init; } = "";
        public string Genre { get; init; } = "";
        public int PlayCount { get; init; }
        public int LikeCount { get; init; }
        public DateTime CreatedAt { get; init; }
    }

    public record GamePlayVm
    {
        public Guid Id { get; init; }
        public Guid AuthorId { get; init; }
        public string Title { get; init; } = "";
        public string AuthorName { get; init; } = "";
        public string Description { get; init; } = "";
        public string GameHtml { get; init; } = "";
        public string Genre { get; init; } = "";
        public int PlayCount { get; init; }
        public int LikeCount { get; init; }
        public bool IsLiked { get; init; }
        public List<GameCommentVm> Comments { get; init; } = new();
    }

    public record GameCommentVm
    {
        public Guid Id { get; init; }
        public string AuthorName { get; init; } = "";
        public string Content { get; init; } = "";
        public DateTime CreatedAt { get; init; }
    }

    public class UploadRequest
    {
        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.MaxLength(120)]
        public string Title { get; set; } = "";
        public string? Description { get; set; }
        [System.ComponentModel.DataAnnotations.Required]
        public string GameHtml { get; set; } = "";
        public string? Genre { get; set; }
        public string? CoverImageUrl { get; set; }
    }

    public record GameCommentRequest(Guid GameId, string Content);
}
