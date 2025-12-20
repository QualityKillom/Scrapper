using Domain.Entities.ForLink;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.ComponentDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkDtos;

namespace Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.ShopDtos;

public record ShopResponse(
    Guid Id,
    string Name,
    string Domain,
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    Guid SettingId,
    string Pattern);