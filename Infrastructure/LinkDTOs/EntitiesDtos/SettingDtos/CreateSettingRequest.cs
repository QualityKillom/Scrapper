namespace Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.SettingDtos;

public record CreateSettingRequest(
    Guid ShopId,
    string? Pattern);