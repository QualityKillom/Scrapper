namespace Domain_Scrapper.ValueObject;

public class Category
{
    public Category() => _links = new();
    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; set; } = null!;

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    private readonly List<Link> _links = new();
    public IReadOnlyCollection<Link> Links => _links.AsReadOnly();

    private readonly List<Component> _components = new();
    public IReadOnlyCollection<Component> Components => _components.AsReadOnly();

    // Методы управления
    internal void AddLink(Link link) => _links.Add(link);
    internal void RemoveLink(Link link) => _links.Remove(link);

    internal void AddComponent(Component component) => _components.Add(component);
    internal void RemoveComponent(Component component) => _components.Remove(component);

    internal void UpdateTimestamp() => UpdatedAt = DateTime.UtcNow;
}