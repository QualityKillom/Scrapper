using Domain.Entities.Forum;
using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.Repositories.Forum;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace UnitTest.Forum;

public class ForumRepositoryTests : IDisposable
{
    private readonly ServiceDbContext _db;
    private readonly ForumRepository _repo;

    public ForumRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ServiceDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db   = new ServiceDbContext(options);
        _repo = new ForumRepository(_db);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public async Task CreateCategory_ShouldPersistToDatabase()
    {
        var cat = await _repo.CreateCategoryAsync("General", "General discussion", "fa-comments", 0);

        Assert.NotEqual(Guid.Empty, cat.Id);
        Assert.Equal("General", cat.Name);
        Assert.True(await _db.ForumCategories.AnyAsync(c => c.Id == cat.Id));
    }

    [Fact]
    public async Task GetCategories_ShouldReturnOnlyActiveCategories()
    {
        await _repo.CreateCategoryAsync("Active Cat", "desc", "fa-comments", 0);

        var inactive = new ForumCategory("Inactive Cat", "desc");
        inactive.Deactivate();
        _db.ForumCategories.Add(inactive);
        await _db.SaveChangesAsync();

        var result = await _repo.GetCategoriesAsync();

        Assert.Single(result);
        Assert.Equal("Active Cat", result[0].Name);
    }

    [Fact]
    public async Task CreateThread_ShouldPersistWithAuthorAndCategory()
    {
        var cat    = await _repo.CreateCategoryAsync("Tech", "Tech talk", "fa-laptop", 0);
        var userId = Guid.NewGuid();

        var thread = await _repo.CreateThreadAsync(cat.Id, userId, "Best GPU 2026?", "What do you think?", null);

        Assert.NotEqual(Guid.Empty, thread.Id);
        Assert.Equal("Best GPU 2026?", thread.Title);
        Assert.Equal(userId, thread.AuthorId);
    }

    [Fact]
    public async Task GetThreads_ShouldReturnPaginatedResults()
    {
        var cat    = await _repo.CreateCategoryAsync("Paginate", "test", "fa-list", 0);
        var userId = Guid.NewGuid();

        for (int i = 1; i <= 5; i++)
            await _repo.CreateThreadAsync(cat.Id, userId, $"Thread {i}", "content", null);

        var (page1, total) = await _repo.GetThreadsAsync(cat.Id, 1, 3);
        var (page2, _)     = await _repo.GetThreadsAsync(cat.Id, 2, 3);

        Assert.Equal(5, total);
        Assert.Equal(3, page1.Count);
        Assert.Equal(2, page2.Count);
    }

    [Fact]
    public async Task CreatePost_ShouldIncrementReplyCount()
    {
        var cat    = await _repo.CreateCategoryAsync("Posts Cat", "desc", "fa-comment", 0);
        var userId = Guid.NewGuid();
        var thread = await _repo.CreateThreadAsync(cat.Id, userId, "Title", "Content", null);

        await _repo.CreatePostAsync(thread.Id, userId, "Reply 1");
        await _repo.CreatePostAsync(thread.Id, userId, "Reply 2");

        var count = await _repo.GetPostCountAsync(thread.Id);
        Assert.Equal(2, count);
    }

    [Fact]
    public async Task ToggleLike_ShouldAddAndRemoveLike()
    {
        var cat    = await _repo.CreateCategoryAsync("Like Cat", "desc", "fa-heart", 0);
        var userId = Guid.NewGuid();
        var thread = await _repo.CreateThreadAsync(cat.Id, userId, "Like test", "content", null);
        var post   = await _repo.CreatePostAsync(thread.Id, userId, "Post to like");

        var liked   = await _repo.ToggleLikeAsync(post.Id, userId);
        var unliked = await _repo.ToggleLikeAsync(post.Id, userId);

        Assert.True(liked);
        Assert.False(unliked);
        Assert.Equal(0, await _repo.GetLikeCountAsync(post.Id));
    }

    [Fact]
    public async Task CreateTag_ShouldPersistWithColor()
    {
        var tag = await _repo.CreateTagAsync("GPU", "#ff5252");

        Assert.NotEqual(Guid.Empty, tag.Id);
        Assert.Equal("GPU", tag.Name);
        Assert.Equal("#ff5252", tag.Color);
    }

    [Fact]
    public async Task GetThread_ShouldIncrementViewCount()
    {
        var cat    = await _repo.CreateCategoryAsync("Views Cat", "desc", "fa-eye", 0);
        var userId = Guid.NewGuid();
        var thread = await _repo.CreateThreadAsync(cat.Id, userId, "View test", "content", null);

        await _repo.GetThreadAsync(thread.Id);
        await _repo.GetThreadAsync(thread.Id);

        var updated = await _db.Threads.FindAsync(thread.Id);
        Assert.Equal(2, updated!.ViewCount);
    }
}
