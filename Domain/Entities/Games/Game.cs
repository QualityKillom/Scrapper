namespace Domain.Entities.Games;

public class Game
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid AuthorId { get; private set; }
    public string AuthorName { get; private set; } = "";
    public string Title { get; private set; } = "";
    public string Description { get; private set; } = "";
    /// <summary>Full self-contained HTML/JS of the game (iframe srcdoc)</summary>
    public string GameHtml { get; private set; } = "";
    public string? CoverImageUrl { get; private set; }
    public string Genre { get; private set; } = "Other";
    public int PlayCount { get; private set; }
    public bool IsPublished { get; private set; } = true;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    public ICollection<GameLike> Likes { get; private set; } = new List<GameLike>();
    public ICollection<GameComment> Comments { get; private set; } = new List<GameComment>();

    protected Game() { }
    public Game(Guid authorId, string authorName, string title,
        string description, string gameHtml, string genre, string? coverImageUrl = null)
    {
        AuthorId       = authorId;
        AuthorName     = authorName;
        Title          = title;
        Description    = description;
        GameHtml       = gameHtml;
        Genre          = genre;
        CoverImageUrl  = coverImageUrl;
    }

    public void IncrementPlays() => PlayCount++;
    public void Publish()   => IsPublished = true;
    public void Unpublish() => IsPublished = false;
}
