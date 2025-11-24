using Domain_Scrapper.LinkEntities;

namespace Domain_Scrapper.ValueObject;

public class Link
{
    public Guid Id { get; private set; } = Guid.NewGuid();

    public Guid ShopId { get; private set; }
    public Guid CategoryId { get; private set; }

    public string Url { get; set; } = null!;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    public Shop Shop { get; private set; } = null!;
    public Category Category { get; private set; } = null!;

    internal void SetShop(Shop shop)
    {
        Shop = shop;
        ShopId = shop.Id;
    }

    internal void SetCategory(Category category)
    {
        Category = category;
        CategoryId = category.Id;
    }

    internal void UpdateTimestamp() => UpdatedAt = DateTime.UtcNow;
}