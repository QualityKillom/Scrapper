namespace Contracts.LinkTypeDtos;

public record LinkTypeResponseWeb(
    Guid Id,
    string Type,
    bool IsActive);