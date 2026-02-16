namespace Contracts.ComponentDtos;

public record ComponentResponse(Guid Id, 
    Guid ShopId, 
    Guid CategoryId, 
    Guid LinkTypeId, 
    string Name,
    bool IsActive,
    DateTime CreatedAt);