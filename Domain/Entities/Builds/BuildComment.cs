namespace Domain.Entities.Builds;

public class BuildComment
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid BuildId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string AuthorName { get; private set; } = "";
    public string Content { get; private set; } = "";
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    public PublishedBuild? Build { get; private set; }

    protected BuildComment() { }
    public BuildComment(Guid buildId, Guid authorId, string authorName, string content)
    {
        BuildId    = buildId;
        AuthorId   = authorId;
        AuthorName = authorName;
        Content    = content;
    }
}
