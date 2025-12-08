using Domain.LinkEntities;

namespace Domain.Entities.ForLink;

public class Link
{
    private Link() { } // для EF

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ShopId { get; private set; }
    public Guid CategoryId { get; private set; }
    public Guid LinkTypeId { get; private set; }
    public string Url { get; private set; } = null!;
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;
    
    
    
    public Shop Shop { get; private set; } = null!;
    public Category Category { get; private set; } = null!;
    public LinkType LinkType { get; private set; } = null!;

    public Link(Guid shopId, Guid categoryId, Guid linkTypeId, string url)
    {
        ShopId = shopId;
        CategoryId = categoryId;
        LinkTypeId = linkTypeId;
        Url = url;
    }

    public void UpdateUrl(string newUrl)
    {
        Url = newUrl;
        UpdatedAt = DateTime.UtcNow;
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