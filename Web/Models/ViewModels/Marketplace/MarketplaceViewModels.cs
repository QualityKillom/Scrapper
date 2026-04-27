using Domain.Entities.Marketplace;
using Domain.Entities.ForLink;

namespace Web.Models.ViewModels.Marketplace;

public class MarketplaceIndexViewModel
{
    public List<ListingCardViewModel> Listings { get; set; } = new();
    public int TotalListings { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public string? Search { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalListings / (double)PageSize);
}

public class ListingCardViewModel
{
    public PcListing Listing { get; set; } = null!;
    public string SellerNick { get; set; } = "Пользователь";
    public string? SellerAvatar { get; set; }
}

public class ListingDetailViewModel
{
    public PcListing Listing { get; set; } = null!;
    public string SellerNick { get; set; } = "Пользователь";
    public string? SellerAvatar { get; set; }
    public bool IsOwner { get; set; }
}

public class CreateListingViewModel
{
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal Price { get; set; }
    public string Condition { get; set; } = "Used";
    public string? ContactPhone { get; set; }
    public string? ContactCity { get; set; }
    public string? ImageUrl { get; set; }
    public List<ComponentLineViewModel> ComponentLines { get; set; } = new();
    public List<Category> AllCategories { get; set; } = new();
}

public class ComponentLineViewModel
{
    public string CategoryName { get; set; } = "";
    public string ComponentName { get; set; } = "";
    public string? ComponentUrl { get; set; }
    public Guid? ComponentId { get; set; }
}

public class MyListingsViewModel
{
    public List<PcListing> Listings { get; set; } = new();
}
