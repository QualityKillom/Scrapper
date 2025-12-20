using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.CategotyDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkTypeDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.SettingDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.ShopDtos;

namespace Web.Models.Pages;

public class AdminPanelViewModel
{
    public List<LinkResponse> Links { get; set; } = new();
    public List<ShopResponseWeb> Shops { get; set; } = new();
    public List<CategoryResponseWeb> Categories { get; set; } = new();
    public List<LinkTypeResponseWeb> LinkTypes { get; set; } = new();
    public List<SettingResponseWeb> Settings { get; set; } = new();
}