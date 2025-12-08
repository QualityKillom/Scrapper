using Domain.LinkEntities;

namespace Domain.Entities.ForLink;

public class Shop
{
    private Shop() { } // EF

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = null!;
    public string Domain { get; private set; } = null!;

    public bool IsActive { get; private set; } = true;

    public Guid SettingId { get; private set; }
    public Setting Setting { get; private set; } = null!;

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    private readonly List<Link> _links = new();
    public IReadOnlyCollection<Link> Links => _links.AsReadOnly();

    private readonly List<Component> _components = new();
    public IReadOnlyCollection<Component> Components => _components.AsReadOnly();

    public Shop(string name, string domain, Setting setting)
    {
        SetName(name);
        SetDomain(domain);
        SetSetting(setting);
    }

    public void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Shop name cannot be empty", nameof(name));

        Name = name;
        Touch();
    }

    public void SetDomain(string domain)
    {
        if (string.IsNullOrWhiteSpace(domain))
            throw new ArgumentException("Domain cannot be empty", nameof(domain));

        Domain = domain.ToLower().Trim();
        Touch();
    }

    public void SetSetting(Setting setting)
    {
        Setting = setting ?? throw new ArgumentNullException(nameof(setting));
        SettingId = setting.Id;
        Touch();
    }

    public Link AddLink(Guid categoryId, Guid linkTypeId, string url)
    {
        var link = new Link(Id, categoryId, linkTypeId, url);
        _links.Add(link);
        Touch();

        return link;
    }

    public Component AddComponent(Guid categoryId, string name)
    {
        var component = new Component(Id, categoryId, name);
        _components.Add(component);
        Touch();

        return component;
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
