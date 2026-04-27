using System.IO.Compression;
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

        // Top 5 scores
        var topScores = await _db.GameScores
            .Where(s => s.GameId == id)
            .OrderByDescending(s => s.Score)
            .Take(5)
            .Select(s => new GameScoreVm { UserName = s.UserName, Score = s.Score })
            .ToListAsync();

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
            TopScores  = topScores,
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
    public IActionResult Upload() => View(new UploadRequest());

    // POST /Games/Upload
    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Upload(UploadRequest req)
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return Challenge();

        // ── Resolve game HTML from file or textarea ──────────────────
        string gameHtml = "";

        if (req.GameFile != null && req.GameFile.Length > 0)
        {
            var ext = Path.GetExtension(req.GameFile.FileName).ToLowerInvariant();
            if (ext is ".zip")
            {
                // Extract HTML from ZIP
                using var stream = req.GameFile.OpenReadStream();
                using var zip    = new ZipArchive(stream, ZipArchiveMode.Read);

                var entry = zip.GetEntry("index.html")
                    ?? zip.Entries.FirstOrDefault(e =>
                        e.FullName.EndsWith(".html", StringComparison.OrdinalIgnoreCase) ||
                        e.FullName.EndsWith(".htm",  StringComparison.OrdinalIgnoreCase));

                if (entry == null)
                {
                    ModelState.AddModelError("GameFile", "ZIP не содержит HTML-файла (нужен index.html или любой .html)");
                    return View(req);
                }

                using var reader = new StreamReader(entry.Open());
                gameHtml = await reader.ReadToEndAsync();
            }
            else if (ext is ".html" or ".htm")
            {
                using var reader = new StreamReader(req.GameFile.OpenReadStream());
                gameHtml = await reader.ReadToEndAsync();
            }
            else
            {
                ModelState.AddModelError("GameFile", "Поддерживаются только .zip и .html файлы");
                return View(req);
            }
        }
        else if (!string.IsNullOrWhiteSpace(req.GameHtml))
        {
            gameHtml = req.GameHtml.Trim();
        }
        else
        {
            ModelState.AddModelError("GameFile", "Загрузите файл (.html или .zip) или вставьте HTML код");
            return View(req);
        }

        if (string.IsNullOrWhiteSpace(req.Title))
        {
            ModelState.AddModelError("Title", "Укажите название игры");
            return View(req);
        }

        if (gameHtml.Length > 3_000_000) // 3 MB hard cap
        {
            ModelState.AddModelError("GameFile", "Игра слишком большая (максимум 3 МБ)");
            return View(req);
        }

        var game = new Game(user.Id, user.Nick ?? user.UserName ?? "Anonymous",
            req.Title.Trim(), req.Description?.Trim() ?? "",
            gameHtml, req.Genre ?? "Other", req.CoverImageUrl);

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

    // POST /Games/SubmitScore  — called by Play page via postMessage relay
    [Authorize, HttpPost]
    public async Task<IActionResult> SubmitScore([FromBody] ScoreRequest req)
    {
        if (req.Score <= 0) return BadRequest();
        var user = await _users.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var existing = await _db.GameScores
            .FirstOrDefaultAsync(s => s.GameId == req.GameId && s.UserId == user.Id);

        if (existing != null)
        {
            existing.TryUpdate(req.Score);
        }
        else
        {
            _db.GameScores.Add(new GameScore(req.GameId, user.Id,
                user.Nick ?? user.UserName ?? "Anonymous", req.Score));
        }
        await _db.SaveChangesAsync();

        // Return refreshed top-5
        var top = await _db.GameScores
            .Where(s => s.GameId == req.GameId)
            .OrderByDescending(s => s.Score)
            .Take(5)
            .Select(s => new { userName = s.UserName, score = s.Score })
            .ToListAsync();

        return Ok(new { success = true, top });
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
        public List<GameScoreVm> TopScores { get; init; } = new();
    }

    public record GameCommentVm
    {
        public Guid Id { get; init; }
        public string AuthorName { get; init; } = "";
        public string Content { get; init; } = "";
        public DateTime CreatedAt { get; init; }
    }

    public record GameScoreVm
    {
        public string UserName { get; init; } = "";
        public int Score { get; init; }
    }

    public class UploadRequest
    {
        [System.ComponentModel.DataAnnotations.MaxLength(120)]
        public string Title { get; set; } = "";
        public string? Description { get; set; }
        public string? GameHtml { get; set; }      // optional — use file OR html
        public string? Genre { get; set; }
        public string? CoverImageUrl { get; set; }
        public IFormFile? GameFile { get; set; }   // .html or .zip
    }

    public record GameCommentRequest(Guid GameId, string Content);
    public record ScoreRequest(Guid GameId, int Score);
}
