using Contracts.CategoryDtos;
using Contracts.LinkDtos;
using Contracts.LinkTypeDtos;
using Contracts.SettingDtos;
using Contracts.ShopDtos;

namespace Web.Models.Pages;

public class AdminPanelViewModel
{
    // Links (paginated)
    public List<LinkResponse> Links      { get; set; } = new();
    public int                TotalLinks { get; set; }
    public int                Page       { get; set; } = 1;
    public int                PageSize   { get; set; } = 25;
    public int TotalPages => (int)Math.Ceiling((double)TotalLinks / PageSize);

    // Active filters
    public Guid?   FilterShopId     { get; set; }
    public Guid?   FilterCategoryId { get; set; }
    public Guid?   FilterLinkTypeId { get; set; }
    public bool?   FilterIsActive   { get; set; }
    public string? FilterSearch     { get; set; }

    // Lookup lists for dropdowns
    public List<ShopResponseWeb>     Shops      { get; set; } = new();
    public List<CategoryResponseWeb> Categories { get; set; } = new();
    public List<LinkTypeResponseWeb> LinkTypes  { get; set; } = new();
    public List<SettingResponseWeb>  Settings   { get; set; } = new();
}
