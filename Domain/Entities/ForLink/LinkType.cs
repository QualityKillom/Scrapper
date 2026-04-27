namespace Domain.Entities.ForLink;

public class LinkType
{
    private LinkType() { } // EF

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Type { get; private set; } = null!;
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;
    
    private readonly List<Link> _links = new();
    public IReadOnlyCollection<Link> Links => _links;
    private readonly List<Component> _components = new();
    public IReadOnlyCollection<Component> Components => _components.AsReadOnly();

    public LinkType(string type)
    {
        SetType(type);
    }

    public void SetType(string type)
    {
        if (string.IsNullOrWhiteSpace(type))
            throw new ArgumentException("LinkType type cannot be empty", nameof(type));

        Type = type;
        Touch();
    }
    
    
    public void Activate()
    {
        IsActive = true;
        UpdatedAt = DateTime.UtcNow;
    }
    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTime.UtcNow;
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}