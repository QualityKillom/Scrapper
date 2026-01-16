namespace Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.CategotyDtos;

public record CategoryResponseWeb(
    Guid Id,
    string Name,
    bool IsActive,
    string Pattern);