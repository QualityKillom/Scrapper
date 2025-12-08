namespace Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkTypeDtos;

public record LinkTypeResponse(
    Guid Id,
    string Type,
    bool IsActive);