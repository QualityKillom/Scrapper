namespace Contracts.ComponentDtos;

public record CreateComponentRequest(
    Guid ShopId,
    Guid CategoryId,
    Guid LinkTypeId,
    string Name);