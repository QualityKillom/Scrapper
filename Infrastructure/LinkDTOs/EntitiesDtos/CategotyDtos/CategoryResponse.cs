using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.CategotyDtos;

public record CategoryResponse(
    Guid Id,
    string Name, 
    bool IsActive,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    Guid SettingId,
    string Pattern);
