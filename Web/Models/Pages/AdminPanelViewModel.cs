using Contracts.CategoryDtos;
using Contracts.LinkDtos;
using Contracts.LinkTypeDtos;
using Contracts.SettingDtos;
using Contracts.ShopDtos;

namespace Web.Models.Pages;

public class AdminPanelViewModel
{
    public List<LinkResponse> Links { get; set; } = new();
    public List<ShopResponseWeb> Shops { get; set; } = new();
    public List<CategoryResponseWeb> Categories { get; set; } = new();
    public List<LinkTypeResponseWeb> LinkTypes { get; set; } = new();
    public List<SettingResponseWeb> Settings { get; set; } = new();
}