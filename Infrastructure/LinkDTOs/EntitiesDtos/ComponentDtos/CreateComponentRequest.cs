namespace Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.ComponentDtos;

public record CreateComponentRequest(
    Guid ShopId,
    Guid CategoryId,
    Guid LinkTypeId,
    string Name);