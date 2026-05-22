namespace Domain.Entities.ForLink;

/// <summary>Запись о неудавшемся скрапинге (товар без картинки или без характеристик).</summary>
public class ScrapingStashEntry
{
    private ScrapingStashEntry() { } // EF

    public Guid     Id        { get; private set; } = Guid.NewGuid();
    public string   Url       { get; private set; } = null!;
    public string   ShopName  { get; private set; } = null!;
    public string   Reason    { get; private set; } = null!;
    public DateTime ScrapedAt { get; private set; } = DateTime.UtcNow;

    public ScrapingStashEntry(string url, string shopName, string reason)
    {
        Url      = url;
        ShopName = shopName;
        Reason   = reason;
    }
}
