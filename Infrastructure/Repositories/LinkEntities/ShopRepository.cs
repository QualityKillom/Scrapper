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
        var shop = new Shop(request.Name, request.Domain);

        if (request.SettingId.HasValue)
        {
            var setting = await _context.Set<Setting>().FindAsync(request.SettingId.Value);
            if (setting == null)
            {
                throw new ArgumentException("Setting not found");
            }
            shop.SetSetting(setting);
            setting.AddShop(shop);
        }

        _context.Set<Shop>().Add(shop);
        await _context.SaveChangesAsync();

        return new ShopResponse(
            shop.Id,
            shop.Name,
            shop.Domain,
            shop.IsActive,
            shop.CreatedAt,
            shop.UpdatedAt,
            shop.SettingId,
            shop.Setting?.Pattern
        );
    }

    public async Task<Shop?> GetByIdAsync(Guid id)
    {
        return await _context.Set<Shop>()
            .Include(s => s.Setting)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task UpdateAsync(Shop shop)
    {
        _context.Set<Shop>().Update(shop);
        await _context.SaveChangesAsync();
    }
}