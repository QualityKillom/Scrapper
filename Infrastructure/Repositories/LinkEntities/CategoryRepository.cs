using Domain.Entities.ForLink;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.CategotyDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.ShopDtos;

namespace Infrastructure_Scrapper.Repositories.LinkEntities;

public class CategoryRepository
{
    private readonly ServiceDbContext _context;

    public CategoryRepository(ServiceDbContext context)
    {
        _context = context;
    }
    public async Task<CategoryResponse> CreateAsync(CreateCategoryRequest request)
    {
        // 1. Создаём Category
        var category = new Category(request.Name);

        // 2. Добавляем в контекст
        _context.Set<Category>().Add(category);

        // 4. Сохраняем
        await _context.SaveChangesAsync();

        // 5. Возвращаем DTO
        return new CategoryResponse(
            category.Id,
            category.Name,
            category.IsActive,
            category.CreatedAt,
            category.UpdatedAt
        );
    }
}