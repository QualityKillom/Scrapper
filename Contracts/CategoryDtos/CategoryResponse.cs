namespace Contracts.CategoryDtos;

public record CategoryResponse(
    Guid Id,
    string Name, 
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    Guid SettingId,
    string Pattern);
