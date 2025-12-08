namespace Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.ShopDtos;

public record CreateShopRequest(
    string Name,
    string Domain,
    string Pattern);