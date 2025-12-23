namespace Domain.Entities.ForLink;

public class Setting
{
    private Setting() { } // EF

    public Guid Id { get; private set; } = Guid.NewGuid();
    private readonly List<Shop> _shops = new();
    public IReadOnlyCollection<Shop> Shops => _shops.AsReadOnly();
    public string Pattern { get; private set; } = null!;
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    public Setting(string pattern)
    { 
        UpdatePattern(pattern);
    }

    public void UpdatePattern(string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            throw new ArgumentException("Pattern cannot be empty", nameof(pattern));

        Pattern = pattern;
        Touch();
    }

    public void AddShop(Shop shop)
    {
        ArgumentNullException.ThrowIfNull(shop);
        if (!_shops.Contains(shop))
        {
            _shops.Add(shop);
        }
        Touch();
    }

    public void RemoveShop(Shop shop)
    {
        ArgumentNullException.ThrowIfNull(shop);
        _shops.Remove(shop);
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