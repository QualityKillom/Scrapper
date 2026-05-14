using System.Text.Json;

namespace Domain.Entities.ForLink;

public class Component
{
    private Component() { } // EF

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ShopId { get; private set; }
    public Guid CategoryId { get; private set; }
    public Guid LinkTypeId { get; private set; }

    public string Name { get; private set; } = null!;
    public string? Url { get; private set; }
    public decimal? Price { get; private set; }
    public string? ImageUrl { get; private set; }
    public string SpecsJson { get; private set; } = "{}";
    public string ImagesJson { get; private set; } = "[]";

    public bool IsActive { get; private set; } = true;

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    public Shop Shop { get; private set; } = null!;
    public Category Category { get; private set; } = null!;
    public LinkType LinkType { get; private set; } = null!;

    public Dictionary<string, string> GetSpecs() =>
        JsonSerializer.Deserialize<Dictionary<string, string>>(SpecsJson) ?? new();

    public List<string> GetImages() =>
        JsonSerializer.Deserialize<List<string>>(ImagesJson) ?? new();

    public Component(Guid shopId, Guid categoryId, Guid linkTypeId, string name, string? url = null)
    {
        ShopId = shopId;
        CategoryId = categoryId;
        LinkTypeId = linkTypeId;
        SetName(name);
        Url = url;
    }

    public void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Component name cannot be empty", nameof(name));

        Name = name.Trim();
        Touch();
    }

    public void SetProductData(decimal? price, string? imageUrl, Dictionary<string, string> specs,
        List<string>? images = null)
    {
        Price    = price;
        ImageUrl = imageUrl;
        SpecsJson  = JsonSerializer.Serialize(specs);
        ImagesJson = JsonSerializer.Serialize(images ?? new List<string>());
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