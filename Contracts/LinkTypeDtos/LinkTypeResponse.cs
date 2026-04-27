namespace Contracts.LinkTypeDtos;

public record LinkTypeResponse(
    Guid Id,
    string Type,
    bool IsActive);