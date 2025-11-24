namespace Domain_Scrapper.ValueObject;

public class Setting
{
    public Setting() => _shops = new();

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Pattern { get; set; } = null!;

    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;

    private readonly List<Shop> _shops = new();
    public IReadOnlyCollection<Shop> Shops => _shops.AsReadOnly();

    internal void AddShop(Shop shop) => _shops.Add(shop);
    internal void UpdateTimestamp() => UpdatedAt = DateTime.UtcNow;
}