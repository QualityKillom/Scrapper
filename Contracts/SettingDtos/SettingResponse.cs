namespace Contracts.SettingDtos;

public record SettingResponse(
    Guid Id,
    Guid ShopId,
    string? Pattern,
    bool IsActive);