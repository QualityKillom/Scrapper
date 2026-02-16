namespace Contracts.CategoryDtos;

public record CategoryResponseWeb(
    Guid Id,
    string Name,
    bool IsActive,
    string Pattern);