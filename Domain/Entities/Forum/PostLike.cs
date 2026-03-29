namespace Domain.Entities.Forum;

public class PostLike
{
    public Guid PostId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    public Post? Post { get; private set; }

    protected PostLike() { }
    public PostLike(Guid postId, Guid userId) { PostId = postId; UserId = userId; }
}
