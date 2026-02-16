namespace Contracts.ShopDtos;

public record ShopResponseWeb(
    Guid Id,
    string Name,
    string Domain,
    bool IsActive
    );