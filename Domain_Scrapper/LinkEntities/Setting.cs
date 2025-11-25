namespace Domain_Scrapper.LinkEntities;

public class Setting
{
    private Setting() { } // EF

    public Guid Id { get; private set; } = Guid.NewGuid();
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

    public void Deactivate()
    {
        IsActive = false;
        Touch();
    }

    private void Touch() => UpdatedAt = DateTime.UtcNow;
}