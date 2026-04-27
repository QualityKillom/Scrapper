namespace Domain.Entities.Marketplace;

public class ListingComponent
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ListingId { get; private set; }
    public string CategoryName { get; private set; } = "";
    public string ComponentName { get; private set; } = "";
    public string? ComponentUrl { get; private set; }
    public Guid? ComponentId { get; private set; }

    public PcListing? Listing { get; private set; }

    protected ListingComponent() { }
    public ListingComponent(Guid listingId, string categoryName, string componentName, string? url = null, Guid? componentId = null)
    {
        ListingId = listingId; CategoryName = categoryName; ComponentName = componentName;
        ComponentUrl = url; ComponentId = componentId;
    }
}
