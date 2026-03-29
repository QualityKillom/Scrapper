namespace Domain.Entities.Marketplace;

public class PcListing
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid SellerId { get; private set; }
    public string Title { get; private set; } = "";
    public string Description { get; private set; } = "";
    public decimal Price { get; private set; }
    public string? ImageUrl { get; private set; }
    public ListingStatus Status { get; private set; } = ListingStatus.Active;
    public string Condition { get; private set; } = "Used";
    public string? ContactPhone { get; private set; }
    public string? ContactCity { get; private set; }
    public int ViewCount { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    public ICollection<ListingComponent> Components { get; private set; } = new List<ListingComponent>();

    protected PcListing() { }
    public PcListing(Guid sellerId, string title, string description, decimal price, string condition)
    {
        SellerId = sellerId; Title = title; Description = description; Price = price; Condition = condition;
    }
    public void Update(string title, string description, decimal price, string? imageUrl, string condition, string? phone, string? city)
    {
        Title = title; Description = description; Price = price; ImageUrl = imageUrl;
        Condition = condition; ContactPhone = phone; ContactCity = city; UpdatedAt = DateTime.UtcNow;
    }
    public void SetStatus(ListingStatus status) { Status = status; UpdatedAt = DateTime.UtcNow; }
    public void IncrementViews() => ViewCount++;
}

public enum ListingStatus { Active, Sold, Archived }
