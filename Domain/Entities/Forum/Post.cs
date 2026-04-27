namespace Domain.Entities.Forum;

public class Post
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ThreadId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string Content { get; private set; } = "";
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    public Thread? Thread { get; private set; }
    public ICollection<PostLike> Likes { get; private set; } = new List<PostLike>();

    protected Post() { }
    public Post(Guid threadId, Guid authorId, string content)
    {
        ThreadId = threadId; AuthorId = authorId; Content = content;
    }
    public void Update(string content) { Content = content; UpdatedAt = DateTime.UtcNow; }
    public void Activate() => IsActive = true;
    public void Deactivate() { IsActive = false; UpdatedAt = DateTime.UtcNow; }
}
