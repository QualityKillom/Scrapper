using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.SettingDtos;

namespace Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.ShopDtos;

public record ShopResponseWeb(
    Guid Id,
    SettingResponseWeb? Setting,
    string Name,
    string Domain,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt);