namespace Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkDtos;

public record UpdateLinkRequest(
    string? Url, 
    Guid? LinkTypeId);