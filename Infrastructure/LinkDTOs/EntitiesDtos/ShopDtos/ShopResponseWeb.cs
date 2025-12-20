namespace Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.ShopDtos;

public record ShopResponseWeb(
    Guid Id,
    string Name,
    string Domain,
    bool IsActive,
    string Pattern);