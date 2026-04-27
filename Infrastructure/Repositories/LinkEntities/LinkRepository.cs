using Contracts.CategoryDtos;
using Contracts.LinkDtos;
using Contracts.LinkTypeDtos;
using Contracts.ShopDtos;

namespace Infrastructure_Scrapper.Repositories.LinkEntities;

public class LinkRepository
{
   private readonly ServiceDbContext _context;

    public LinkRepository(ServiceDbContext context)
    {
        _context = context;
    }
// ===============================================
//    LINKS API
// ===============================================
    public async Task<List<LinkResponse>> GetLinksApiAsync(
        Guid? shopId,
        Guid? categoryId,
        bool? isActive)
    {
        var query = _context.Set<Link>()
            .Include(l => l.Shop)
            .Include(l => l.Category)
            .AsQueryable();

        if (shopId.HasValue)
            query = query.Where(l => l.ShopId == shopId.Value);

        if (categoryId.HasValue)
            query = query.Where(l => l.CategoryId == categoryId.Value);

        if (isActive.HasValue)
            query = query.Where(l => l.IsActive == isActive.Value);

        var links = await query.ToListAsync();
        
        // Mapster маппинг
        return links.Adapt<List<LinkResponse>>();
    }
    // ===============================================
//    LINKS Web (paginated + filtered)
// ===============================================
    public async Task<(List<LinkResponse> Items, int TotalCount)> GetLinksWebPagedAsync(
        int page,
        int pageSize,
        Guid?   shopId      = null,
        Guid?   categoryId  = null,
        Guid?   linkTypeId  = null,
        bool?   isActive    = null,
        string? search      = null)
    {
        var query = _context.Set<Link>()
            .Include(l => l.Shop)
            .Include(l => l.Category)
                .ThenInclude(c => c.Setting)
            .Include(l => l.LinkType)
            .AsNoTracking()
            .AsQueryable();

        if (shopId.HasValue)
            query = query.Where(l => l.ShopId == shopId.Value);
        if (categoryId.HasValue)
            query = query.Where(l => l.CategoryId == categoryId.Value);
        if (linkTypeId.HasValue)
            query = query.Where(l => l.LinkTypeId == linkTypeId.Value);
        if (isActive.HasValue)
            query = query.Where(l => l.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(l => l.Url.Contains(search));

        var total = await query.CountAsync();

        var links = await query
            .OrderByDescending(l => l.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = links.Select(l => new LinkResponse(
            l.Id,
            l.Shop != null ? new ShopResponseWeb(l.Shop.Id, l.Shop.Name, l.Shop.Domain, l.Shop.IsActive) : null,
            l.Category != null ? new CategoryResponseWeb(l.Category.Id, l.Category.Name, l.Category.IsActive,
                l.Category.Setting?.Pattern ?? "") : null,
            l.LinkType != null ? new LinkTypeResponseWeb(l.LinkType.Id, l.LinkType.Type, l.LinkType.IsActive) : null,
            l.Url,
            l.IsActive,
            l.CreatedAt,
            l.UpdatedAt
        )).ToList();

        return (items, total);
    }
    public async Task<LinkResponse?> GetByIdAsync(Guid id)
    {
        var link = await _context.Set<Link>()
            .Include(l => l.Shop)
            .Include(l => l.Category)
            .FirstOrDefaultAsync(l => l.Id == id);

        return link?.Adapt<LinkResponse>();
    }

    public async Task<LinkResponse> CreateAsync(CreateLinkRequest request)
    {
        // Создаём entity через конструктор (ваш DDD подход)
        var link = new Link(
            request.ShopId,
            request.CategoryId,
            request.LinkTypeId,
            request.Url
        );

        _context.Set<Link>().Add(link);
        await _context.SaveChangesAsync();

        return link.Adapt<LinkResponse>();
    }

    public async Task<bool> UpdateAsync(Guid id, UpdateLinkRequest request)
    {
        var link = await _context.Set<Link>().FindAsync(id);
        if (link is null) return false;

        // Используем методы entity (DDD подход)
        if (!string.IsNullOrWhiteSpace(request.Url))
            link.UpdateUrl(request.Url);

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var link = await _context.Set<Link>().FindAsync(id);
        if (link is null) return false;

        _context.Set<Link>().Remove(link);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ActivateAsync(Guid id)
    {
        var link = await _context.Set<Link>().FindAsync(id);
        if (link is null) return false;

        link.Activate();
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeactivateAsync(Guid id)
    {
        var link = await _context.Set<Link>().FindAsync(id);
        if (link is null) return false;

        link.Deactivate();
        await _context.SaveChangesAsync();
        return true;
    }
}