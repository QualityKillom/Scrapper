using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.SettingDtos;

namespace Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.ShopDtos;

public record UpdateShopRequest(
    string? Name,
    string? Domain,
    SettingResponseWeb? Settings);