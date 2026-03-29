using Domain.Entities.ForLink;

namespace Web.Models.ViewModels.Products;

public class ProductsIndexViewModel
{
    public List<Component> Components { get; set; } = new();
    public int TotalComponents { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public Guid? FilterCategoryId { get; set; }
    public Guid? FilterShopId { get; set; }
    public string? FilterSearch { get; set; }
    public List<Category> AllCategories { get; set; } = new();
    public List<Shop> AllShops { get; set; } = new();
    public int TotalPages => (int)Math.Ceiling(TotalComponents / (double)PageSize);
}

public class ProductDetailViewModel
{
    public Component Component { get; set; } = null!;
    public Dictionary<string, string> Specs { get; set; } = new();
    public List<Component> RelatedComponents { get; set; } = new();
}
