using Domain.Entities.ForLink;

namespace Web.Models.ViewModels.Products;

public class ProductsIndexViewModel
{
    public List<ProductGroup> Groups { get; set; } = new();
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
    public List<ProductOffer> Offers { get; set; } = new();
    public List<Component> RelatedComponents { get; set; } = new();
}

/// <summary>Группа одинаковых товаров (один товар в нескольких магазинах).</summary>
public class ProductGroup
{
    public Guid RepresentativeId { get; set; }   // id самого дешёвого варианта (для ссылки на деталь)
    public string DisplayName { get; set; } = "";
    public string? ImageUrl { get; set; }
    public Category? Category { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public int ShopCount { get; set; }
    public List<ProductOffer> Offers { get; set; } = new();
}

/// <summary>Конкретное предложение товара в магазине.</summary>
public class ProductOffer
{
    public Guid ComponentId { get; set; }
    public string ShopName { get; set; } = "";
    public decimal? Price { get; set; }
    public string? Url { get; set; }
    public string Name { get; set; } = "";
}
