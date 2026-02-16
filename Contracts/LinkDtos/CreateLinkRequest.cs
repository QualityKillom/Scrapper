namespace Contracts.LinkDtos;

public record CreateLinkRequest(
    Guid ShopId, 
    Guid CategoryId,
    Guid LinkTypeId,
    string? Url);