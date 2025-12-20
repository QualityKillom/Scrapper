namespace Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.SettingDtos;

public record SettingResponseWeb(
    Guid Id,
    string Pattern,
    bool IsActive);