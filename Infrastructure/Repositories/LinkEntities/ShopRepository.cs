using Domain.Entities.ForLink;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.SettingDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.ShopDtos;
using Mapster;

namespace Infrastructure_Scrapper.Repositories.LinkEntities;

public class ShopRepository
{
    private readonly ServiceDbContext _context;

    public ShopRepository(ServiceDbContext context)
    {
        _context = context;
    }
    public async Task<ShopResponse> CreateAsync(CreateShopRequest request)
    {
        var setting = new Setting(request.Pattern);

        // 2. Создаём Shop
        var shop = new Shop(request.Name, request.Domain, request.SettingId);

        // 3. Добавляем в контекст
        _context.Set<Setting>().Add(setting);
        _context.Set<Shop>().Add(shop);

        // 4. Сохраняем
        await _context.SaveChangesAsync();

        // 5. Возвращаем DTO
        return new ShopResponse(
            shop.Id,
            shop.Name,
            shop.Domain,
            shop.IsActive,
            shop.CreatedAt,
            shop.UpdatedAt,
            
            shop.SettingId,
            setting.Pattern
        );
    }
}