using Domain.Entities.ForLink;
using Infrastructure_Scrapper.DAL;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Infrastructure_Scrapper.Repositories.Components;

public class ComponentRepository
{
    private readonly ServiceDbContext _db;
    public ComponentRepository(ServiceDbContext db) => _db = db;

    public async Task<(List<Component> Items, int Total)> GetPagedAsync(
        int page, int pageSize, Guid? categoryId = null, Guid? shopId = null,
        string? search = null, bool? isActive = null, CancellationToken ct = default)
    {
        var q = _db.Components
            .Include(c => c.Shop)
            .Include(c => c.Category)
            .AsQueryable();

        if (categoryId.HasValue) q = q.Where(c => c.CategoryId == categoryId.Value);
        if (shopId.HasValue) q = q.Where(c => c.ShopId == shopId.Value);
        if (isActive.HasValue) q = q.Where(c => c.IsActive == isActive.Value);
        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(c => c.Name.Contains(search));

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return (items, total);
    }

    public Task<Component?> GetAsync(Guid id, CancellationToken ct = default) =>
        _db.Components.Include(c => c.Shop).Include(c => c.Category)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

    public Task<List<Component>> GetByCategoryAsync(Guid categoryId, int limit = 50, CancellationToken ct = default) =>
        _db.Components.Where(c => c.CategoryId == categoryId && c.IsActive)
            .OrderByDescending(c => c.CreatedAt).Take(limit).ToListAsync(ct);

    public Task<List<Component>> SearchAsync(string query, int limit = 20, CancellationToken ct = default) =>
        _db.Components.Where(c => c.IsActive && c.Name.Contains(query))
            .Take(limit).ToListAsync(ct);

    public Dictionary<string, string> GetSpecs(Component c)
    {
        if (string.IsNullOrEmpty(c.SpecsJson)) return new();
        try { return JsonSerializer.Deserialize<Dictionary<string, string>>(c.SpecsJson) ?? new(); }
        catch { return new(); }
    }
}
