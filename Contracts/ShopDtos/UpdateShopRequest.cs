namespace Contracts.ShopDtos;

public record UpdateShopRequest(
    string? Name,
    string? Domain);