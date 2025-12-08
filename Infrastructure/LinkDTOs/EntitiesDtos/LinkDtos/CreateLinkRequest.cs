namespace Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkDtos;

public record CreateLinkRequest(
    Guid ShopId, 
    Guid CategoryId,
    Guid LinkTypeId,
    string? Url);