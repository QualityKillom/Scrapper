using Domain.Entities.Forum;
using Infrastructure_Scrapper.DAL;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure_Scrapper.Repositories.Forum;

public class ForumRepository
{
    private readonly ServiceDbContext _db;
    public ForumRepository(ServiceDbContext db) => _db = db;

    // ── Categories ──────────────────────────────────────────────────
    public Task<List<ForumCategory>> GetCategoriesAsync(CancellationToken ct = default) =>
        _db.ForumCategories.Where(c => c.IsActive).OrderBy(c => c.SortOrder).ThenBy(c => c.Name).ToListAsync(ct);

    public Task<ForumCategory?> GetCategoryAsync(Guid id, CancellationToken ct = default) =>
        _db.ForumCategories.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<ForumCategory> CreateCategoryAsync(string name, string description, string icon, int sortOrder, CancellationToken ct = default)
    {
        var cat = new ForumCategory(name, description, icon, sortOrder);
        _db.ForumCategories.Add(cat);
        await _db.SaveChangesAsync(ct);
        return cat;
    }

    // ── Threads ─────────────────────────────────────────────────────
    public async Task<(List<Domain.Entities.Forum.Thread> Items, int Total)> GetThreadsAsync(
        Guid? categoryId, int page, int pageSize, CancellationToken ct = default)
    {
        var q = _db.Threads.Where(t => t.IsActive);
        if (categoryId.HasValue) q = q.Where(t => t.CategoryId == categoryId.Value);
        var total = await q.CountAsync(ct);
        var items = await q
            .Include(t => t.Tags).ThenInclude(tt => tt.Tag)
            .OrderByDescending(t => t.IsPinned)
            .ThenByDescending(t => t.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public async Task<Domain.Entities.Forum.Thread?> GetThreadAsync(Guid id, CancellationToken ct = default)
    {
        var thread = await _db.Threads
            .Include(t => t.Category)
            .Include(t => t.Tags).ThenInclude(tt => tt.Tag)
            .FirstOrDefaultAsync(t => t.Id == id, ct);
        if (thread != null) { thread.IncrementViews(); await _db.SaveChangesAsync(ct); }
        return thread;
    }

    public async Task<Domain.Entities.Forum.Thread> CreateThreadAsync(
        Guid categoryId, Guid authorId, string title, string content, List<Guid>? tagIds,
        string? imageUrl = null, CancellationToken ct = default)
    {
        var thread = new Domain.Entities.Forum.Thread(categoryId, authorId, title, content);
        if (!string.IsNullOrWhiteSpace(imageUrl)) thread.SetImage(imageUrl);
        _db.Threads.Add(thread);
        await _db.SaveChangesAsync(ct);
        if (tagIds != null)
        {
            foreach (var tid in tagIds)
                _db.ThreadTags.Add(new ThreadTag(thread.Id, tid));
            await _db.SaveChangesAsync(ct);
        }
        return thread;
    }

    // ── Posts ────────────────────────────────────────────────────────
    public async Task<List<Post>> GetPostsAsync(Guid threadId, CancellationToken ct = default) =>
        await _db.Posts.Where(p => p.ThreadId == threadId && p.IsActive)
            .OrderBy(p => p.CreatedAt).ToListAsync(ct);

    public async Task<Post> CreatePostAsync(Guid threadId, Guid authorId, string content, CancellationToken ct = default)
    {
        var post = new Post(threadId, authorId, content);
        _db.Posts.Add(post);
        await _db.SaveChangesAsync(ct);
        return post;
    }

    public async Task<bool> ToggleLikeAsync(Guid postId, Guid userId, CancellationToken ct = default)
    {
        var existing = await _db.PostLikes.FindAsync(new object[] { postId, userId }, ct);
        if (existing != null)
        {
            _db.PostLikes.Remove(existing);
            await _db.SaveChangesAsync(ct);
            return false;
        }
        _db.PostLikes.Add(new PostLike(postId, userId));
        await _db.SaveChangesAsync(ct);
        return true;
    }

    // ── Tags ─────────────────────────────────────────────────────────
    public Task<List<Tag>> GetTagsAsync(CancellationToken ct = default) =>
        _db.Tags.OrderBy(t => t.Name).ToListAsync(ct);

    public async Task<Tag> CreateTagAsync(string name, string color, CancellationToken ct = default)
    {
        var tag = new Tag(name, color);
        _db.Tags.Add(tag);
        await _db.SaveChangesAsync(ct);
        return tag;
    }

    // ── Stats ────────────────────────────────────────────────────────
    public Task<int> GetPostCountAsync(Guid threadId, CancellationToken ct = default) =>
        _db.Posts.CountAsync(p => p.ThreadId == threadId && p.IsActive, ct);

    public Task<int> GetLikeCountAsync(Guid postId, CancellationToken ct = default) =>
        _db.PostLikes.CountAsync(l => l.PostId == postId, ct);

    public Task<bool> UserLikedPostAsync(Guid postId, Guid userId, CancellationToken ct = default) =>
        _db.PostLikes.AnyAsync(l => l.PostId == postId && l.UserId == userId, ct);
}
