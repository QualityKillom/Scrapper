using Domain.Entities.Builds;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Web.DAL;
using Web.Identity.Entities;

namespace Web.Controllers;

public class BuildsController : Controller
{
    private readonly WebDbContext _db;
    private readonly UserManager<WebUser> _users;

    public BuildsController(WebDbContext db, UserManager<WebUser> users)
    {
        _db    = db;
        _users = users;
    }

    // GET /Builds  — public feed of ALL published builds (anyone can view)
    // ?sort=new (default) | popular | expensive | cheap
    // ?q=...           full-text search by name/description
    public async Task<IActionResult> Index(int page = 1, string? sort = null, string? q = null)
    {
        const int pageSize = 12;

        IQueryable<PublishedBuild> query = _db.PublishedBuilds;

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            query = query.Where(b =>
                b.Name.ToLower().Contains(term) ||
                b.Description.ToLower().Contains(term) ||
                b.AuthorName.ToLower().Contains(term));
        }

        query = sort switch
        {
            "popular"   => query.OrderByDescending(b => b.Likes.Count).ThenByDescending(b => b.CreatedAt),
            "expensive" => query.OrderByDescending(b => b.TotalPrice),
            "cheap"     => query.OrderBy(b => b.TotalPrice),
            _           => query.OrderByDescending(b => b.CreatedAt) // "new"
        };

        var total = await query.CountAsync();
        var builds = await query
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(b => new BuildCardVm
            {
                Id             = b.Id,
                Name           = b.Name,
                AuthorName     = b.AuthorName,
                Description    = b.Description,
                TotalPrice     = b.TotalPrice,
                ComponentCount = b.ComponentCount,
                LikeCount      = b.Likes.Count,
                CommentCount   = b.Comments.Count,
                CreatedAt      = b.CreatedAt
            }).ToListAsync();

        ViewBag.Page       = page;
        ViewBag.TotalPages = (int)Math.Ceiling(total / (double)pageSize);
        ViewBag.Sort       = sort ?? "new";
        ViewBag.Query      = q ?? "";
        ViewBag.IsMine     = false;
        return View(builds);
    }

    // GET /Builds/My  — only the current user's builds
    [Authorize]
    public async Task<IActionResult> My(int page = 1)
    {
        var userId = Guid.Parse(_users.GetUserId(User)!);
        const int pageSize = 12;
        var query = _db.PublishedBuilds
            .Where(b => b.AuthorId == userId)
            .OrderByDescending(b => b.CreatedAt);
        var total = await query.CountAsync();
        var builds = await query
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(b => new BuildCardVm
            {
                Id             = b.Id,
                Name           = b.Name,
                AuthorName     = b.AuthorName,
                Description    = b.Description,
                TotalPrice     = b.TotalPrice,
                ComponentCount = b.ComponentCount,
                LikeCount      = b.Likes.Count,
                CommentCount   = b.Comments.Count,
                CreatedAt      = b.CreatedAt
            }).ToListAsync();

        ViewBag.Page       = page;
        ViewBag.TotalPages = (int)Math.Ceiling(total / (double)pageSize);
        ViewBag.Sort       = "new";
        ViewBag.Query      = "";
        ViewBag.IsMine     = true;
        return View("Index", builds);
    }

    // GET /Builds/Detail/{id}
    public async Task<IActionResult> Detail(Guid id)
    {
        var build = await _db.PublishedBuilds
            .Include(b => b.Likes)
            .Include(b => b.Comments)
            .FirstOrDefaultAsync(b => b.Id == id);
        if (build == null) return NotFound();

        build.IncrementViews();
        await _db.SaveChangesAsync();

        var userId = _users.GetUserId(User);
        bool liked = userId != null
            && build.Likes.Any(l => l.UserId.ToString() == userId);

        var vm = new BuildDetailVm
        {
            Id             = build.Id,
            Name           = build.Name,
            AuthorId       = build.AuthorId,
            AuthorName     = build.AuthorName,
            Description    = build.Description,
            BuildJson      = build.BuildJson,
            TotalPrice     = build.TotalPrice,
            ComponentCount = build.ComponentCount,
            ViewCount      = build.ViewCount,
            LikeCount      = build.Likes.Count,
            IsLiked        = liked,
            CreatedAt      = build.CreatedAt,
            Comments       = build.Comments.OrderBy(c => c.CreatedAt).Select(c => new BuildCommentVm
            {
                Id         = c.Id,
                AuthorName = c.AuthorName,
                Content    = c.Content,
                CreatedAt  = c.CreatedAt
            }).ToList()
        };
        return View(vm);
    }

    // POST /Builds/Publish
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Publish([FromBody] PublishRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Name))
            return BadRequest(new { error = "Введите название" });

        var user = await _users.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var build = new PublishedBuild(
            user.Id, user.Nick ?? user.UserName ?? "Anonymous",
            req.Name.Trim(), req.Description?.Trim() ?? "",
            req.BuildJson ?? "{}", req.TotalPrice, req.ComponentCount);

        _db.PublishedBuilds.Add(build);
        await _db.SaveChangesAsync();
        return Ok(new { id = build.Id });
    }

    // POST /Builds/Like/{id}
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Like(Guid id)
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var existing = await _db.BuildLikes
            .FirstOrDefaultAsync(l => l.BuildId == id && l.UserId == user.Id);

        if (existing != null)
        {
            _db.BuildLikes.Remove(existing);
            await _db.SaveChangesAsync();
            return Ok(new { liked = false, count = await _db.BuildLikes.CountAsync(l => l.BuildId == id) });
        }

        _db.BuildLikes.Add(new BuildLike(id, user.Id));
        await _db.SaveChangesAsync();
        return Ok(new { liked = true, count = await _db.BuildLikes.CountAsync(l => l.BuildId == id) });
    }

    // POST /Builds/Comment
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Comment([FromBody] CommentRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Content))
            return BadRequest();

        var user = await _users.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var comment = new BuildComment(req.BuildId, user.Id,
            user.Nick ?? user.UserName ?? "Anonymous",
            req.Content.Trim()[..Math.Min(req.Content.Trim().Length, 1000)]);
        _db.BuildComments.Add(comment);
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
    public record BuildCardVm
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = "";
        public string AuthorName { get; init; } = "";
        public string Description { get; init; } = "";
        public decimal TotalPrice { get; init; }
        public int ComponentCount { get; init; }
        public int LikeCount { get; init; }
        public int CommentCount { get; init; }
        public DateTime CreatedAt { get; init; }
    }

    public record BuildDetailVm
    {
        public Guid Id { get; init; }
        public Guid AuthorId { get; init; }
        public string Name { get; init; } = "";
        public string AuthorName { get; init; } = "";
        public string Description { get; init; } = "";
        public string BuildJson { get; init; } = "{}";
        public decimal TotalPrice { get; init; }
        public int ComponentCount { get; init; }
        public int ViewCount { get; init; }
        public int LikeCount { get; init; }
        public bool IsLiked { get; init; }
        public DateTime CreatedAt { get; init; }
        public List<BuildCommentVm> Comments { get; init; } = new();
    }

    public record BuildCommentVm
    {
        public Guid Id { get; init; }
        public string AuthorName { get; init; } = "";
        public string Content { get; init; } = "";
        public DateTime CreatedAt { get; init; }
    }

    public record PublishRequest(string Name, string? Description, string? BuildJson, decimal TotalPrice, int ComponentCount);
    public record CommentRequest(Guid BuildId, string Content);
}
