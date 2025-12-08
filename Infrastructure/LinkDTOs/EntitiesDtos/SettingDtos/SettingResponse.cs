namespace Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.SettingDtos;

public record SettingResponse(
    Guid Id,
    Guid ShopId,
    string? Pattern,
    bool IsActive);