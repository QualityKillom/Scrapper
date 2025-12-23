namespace Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.ShopDtos;

public record CreateShopRequest(
    string Name,
    string Domain,
    Guid? SettingId,
    string Pattern);