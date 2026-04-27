namespace Domain.Entities.Games;

public class GameComment
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid GameId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string AuthorName { get; private set; } = "";
    public string Content { get; private set; } = "";
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

    public Game? Game { get; private set; }

    protected GameComment() { }
    public GameComment(Guid gameId, Guid authorId, string authorName, string content)
    {
        GameId     = gameId;
        AuthorId   = authorId;
        AuthorName = authorName;
        Content    = content;
    }
}
