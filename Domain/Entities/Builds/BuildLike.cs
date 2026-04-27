namespace Domain.Entities.Builds;

public class BuildLike
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid BuildId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    public PublishedBuild? Build { get; private set; }

    protected BuildLike() { }
    public BuildLike(Guid buildId, Guid userId)
    {
        BuildId = buildId;
        UserId  = userId;
    }
}
