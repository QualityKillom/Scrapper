namespace Contracts.SettingDtos;

public record SettingResponseWeb(
    Guid Id,
    string Pattern,
    bool IsActive);