using System.Runtime.CompilerServices;
using Domain.Entities.ForLink;

namespace Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkDtos;

public record LinkResponse(
    Guid Id, 
    Guid ShopId, 
    Guid CategoryId, 
    Guid LinkTypeId, 
    string? Url,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    LinkType LinkType,
    Shop ShopName,
    Category CategoryName );