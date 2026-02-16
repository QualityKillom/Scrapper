namespace Contracts.LinkDtos;

public record UpdateLinkRequest(
    string? Url, 
    Guid? LinkTypeId);