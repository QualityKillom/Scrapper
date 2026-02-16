namespace Contracts.ShopDtos;

public record ShopResponse(
    Guid Id,
    string Name,
    string Domain,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt);