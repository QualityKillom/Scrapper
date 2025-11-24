namespace Domain_Scrapper.ValueObject;

public class Shop
{
    public Shop() => _links = new List<Link>();

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; set; } = null!;
    public string Domain { get; set; } = null!;

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    public Guid SettingId { get; private set; }
    public Setting Setting { get; private set; } = null!;

    private readonly List<Link> _links = new();
    public IReadOnlyCollection<Link> Links => _links.AsReadOnly();

    private readonly List<Component> _components = new();
    public IReadOnlyCollection<Component> Components => _components.AsReadOnly();

    // Управление связями
    internal void SetSetting(Setting setting)
    {
        Setting = setting;
        SettingId = setting.Id;
    }

    internal void AddLink(Link link)
    {
        link.SetShop(this);
        _links.Add(link);
    }

    internal void AddComponent(Component component)
    {
        component.SetShop(this);
        _components.Add(component);
    }

    internal void UpdateTimestamp() => UpdatedAt = DateTime.UtcNow;
}