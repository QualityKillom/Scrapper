namespace Domain.Entities.Builds;

public class PublishedBuild
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid AuthorId { get; private set; }
    public string AuthorName { get; private set; } = "";
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";
    public string BuildJson { get; private set; } = "{}";
    public decimal TotalPrice { get; private set; }
    public int ComponentCount { get; private set; }
    public int ViewCount { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    public ICollection<BuildLike> Likes { get; private set; } = new List<BuildLike>();
    public ICollection<BuildComment> Comments { get; private set; } = new List<BuildComment>();

    protected PublishedBuild() { }

    public PublishedBuild(Guid authorId, string authorName, string name,
        string description, string buildJson, decimal totalPrice, int componentCount)
    {
        AuthorId       = authorId;
        AuthorName     = authorName;
        Name           = name;
        Description    = description;
        BuildJson      = buildJson;
        TotalPrice     = totalPrice;
        ComponentCount = componentCount;
    }

    public void IncrementViews() => ViewCount++;
    public void Update(string name, string description)
    {
        Name        = name;
        Description = description;
        UpdatedAt   = DateTime.UtcNow;
    }
}
