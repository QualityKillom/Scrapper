using Domain.LinkEntities;

namespace Domain.Entities.ForLink;

public class Component
{
    private Component() { } // EF

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ShopId { get; private set; }
    public Guid CategoryId { get; private set; }
    public Guid LinkTypeId { get; private set; }

    public string Name { get; private set; } = null!;
    public bool IsActive { get; private set; } = true;

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    
    
    public Shop Shop { get; private set; } = null!;
    public Category Category { get; private set; } = null!;
    public LinkType LinkType { get; private set; } = null!;
    
    public Component(Guid shopId, Guid categoryId, string name)
    {
        ShopId = shopId;
        CategoryId = categoryId;
        SetName(name);
    }

    public void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Component name cannot be empty", nameof(name));

        Name = name.Trim().ToLower();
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