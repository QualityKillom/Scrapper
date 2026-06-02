namespace Domain.Entities.Forum;

public class Thread
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid CategoryId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string Title { get; private set; } = "";
    public string Content { get; private set; } = "";
    public bool IsPinned { get; private set; }
    public bool IsLocked { get; private set; }
    public bool IsActive { get; private set; } = true;
    public int ViewCount { get; private set; }
    public string? ImageUrl { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    public ForumCategory? Category { get; private set; }
    public ICollection<Post> Posts { get; private set; } = new List<Post>();
    public ICollection<ThreadTag> Tags { get; private set; } = new List<ThreadTag>();

    protected Thread() { }
    public Thread(Guid categoryId, Guid authorId, string title, string content)
    {
        CategoryId = categoryId; AuthorId = authorId; Title = title; Content = content;
    }
    public void Update(string title, string content) { Title = title; Content = content; UpdatedAt = DateTime.UtcNow; }
    public void SetImage(string? imageUrl) { ImageUrl = string.IsNullOrWhiteSpace(imageUrl) ? null : imageUrl.Trim(); }
    public void IncrementViews() => ViewCount++;
    public void Pin() => IsPinned = true;
    public void Unpin() => IsPinned = false;
    public void Lock() => IsLocked = true;
    public void Unlock() => IsLocked = false;
    public void Activate() => IsActive = true;
    public void Deactivate() { IsActive = false; UpdatedAt = DateTime.UtcNow; }
}
