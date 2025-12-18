using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.CategotyDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkTypeDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.ShopDtos;

namespace Web.Models.Pages;

public class AdminPanelViewModel
{
    public List<LinkResponse> Links { get; set; } = new();
    public List<ShopResponse> Shops { get; set; } = new();
    public List<CategoryResponse> Categories { get; set; } = new();
    public List<LinkTypeResponse> LinkTypes { get; set; } = new();
}