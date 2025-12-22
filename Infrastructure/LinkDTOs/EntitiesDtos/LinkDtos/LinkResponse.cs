using System.Runtime.CompilerServices;
using Domain.Entities.ForLink;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.CategotyDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkTypeDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.ShopDtos;

namespace Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkDtos;

public record LinkResponse(
    Guid Id, 
    ShopResponseWeb? Shop, 
    CategoryResponseWeb? Category, 
    LinkTypeResponseWeb? LinkType, 
    string? Url,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt );