using Contracts.CategoryDtos;

namespace Contracts.LinkDtos;

public record LinkResponse(
    Guid Id, 
    ShopResponseWeb? Shop, 
    CategoryResponseWeb? Category, 
    LinkTypeResponseWeb? LinkType, 
    string? Url,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt );