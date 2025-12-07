namespace Infrastructure_Scrapper.Repositories.LinkEntities;

public class LinkRepository
{
    private readonly ServiceDbContext _db;

    public LinkRepository(ServiceDbContext db)
    {
        _db = db;
    }

    public async Task<IEnumerable<Link>> GetLinksAsync(
        Guid? shopId = null,
        Guid? categoryId = null,
        bool? isActive = null)
    {
        var query = _db.Links.AsQueryable();

        if (shopId.HasValue)
            query = query.Where(l => l.ShopId == shopId);

        if (categoryId.HasValue)
            query = query.Where(l => l.CategoryId == categoryId);

        if (isActive.HasValue)
            query = query.Where(l => l.IsActive == isActive);

        return await query
            .OrderByDescending(l => l.CreatedAt)
            .ToListAsync();
    }
}