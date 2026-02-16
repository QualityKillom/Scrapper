namespace Contracts.CategoryDtos;

public record CreateCategoryRequest(
    string? Name,
    string Pattern);