namespace Domain.Entities.ForLink;

public class Category
{
    private Category() { } // EF

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = null!;
    public bool IsActive { get; private set; }

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;
    
    public Guid SettingId { get; private set; }
    public Setting Setting { get; private set; } = null!;
    public ICollection<Setting> Settings { get; private set; } = new List<Setting>();
    
    private readonly List<Link> _links = new();
    public IReadOnlyCollection<Link> Links => _links;
    
    private readonly List<Component> _components = new();
    public IReadOnlyCollection<Component> Components => _components.AsReadOnly();

    public Category(string name, Guid settingId)
    {
        SetName(name);
        SettingId = settingId;
    }

    public void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Category name cannot be empty", nameof(name));

        Name = name;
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