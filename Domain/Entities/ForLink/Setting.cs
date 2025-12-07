namespace Domain.LinkEntities;

public class Setting
{
    private Setting() { } // EF

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ShopId { get; private set; }
    public Shop Shop { get; private set; }
    public string Pattern { get; private set; } = null!;
    public bool IsActive { get; private set; } = true;
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    public Setting(Guid shopId, string pattern)
    {
        ShopId = shopId;
        UpdatePattern(pattern);
    }

    public void UpdatePattern(string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
            throw new ArgumentException("Pattern cannot be empty", nameof(pattern));

        Pattern = pattern;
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