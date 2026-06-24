using Domain.Entities.ForLink;
using Infrastructure_Scrapper.DAL;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Infrastructure_Scrapper.Repositories.Components;

public class ComponentRepository
{
    private readonly ServiceDbContext _db;
    public ComponentRepository(ServiceDbContext db) => _db = db;

    // ──────────────────────────────────────────────────────────────
    //  Группировка одинаковых товаров (один товар в разных магазинах)
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Ключ группировки товара — работает для ВСЕХ категорий (видеокарты, CPU, материнки,
    /// SSD, память и т.д.). Основной сигнал — артикул/MPN, например "GV-N3050WF2OCV2-6GD",
    /// "PRIME-B760-PLUS", "BX8071512400" — он одинаков у одного товара в разных магазинах,
    /// независимо от того, в скобках он или нет.
    /// Если сильный артикул не найден — fallback на нормализованное название в пределах категории.
    /// </summary>
    public static string ExtractGroupKey(string name, Guid categoryId)
    {
        if (string.IsNullOrWhiteSpace(name)) return "ID:" + Guid.NewGuid();

        // Токенизируем по пробелам и пунктуации (скобки/запятые/слэши убираем),
        // дефис и подчёркивание ОСТАВЛЯЕМ внутри токена — они часть артикула.
        var tokens = Regex.Split(name, @"[\s,;:/()\[\]""']+")
            .Select(t => t.Trim().Trim('.', '-', '_'))
            .Where(t => t.Length > 0);

        // «Сильный» артикул:
        //   • есть и буквы, и цифры;
        //   • длиной >= 6;
        //   • содержит дефис/подчёркивание ИЛИ длиной >= 9
        //     (отсекает "RTX3050", "GDDR6", "LGA1700" — это не артикулы, а спецификации).
        var mpn = tokens
            .Where(t => t.Length >= 6
                     && t.Any(char.IsLetter) && t.Any(char.IsDigit)
                     && (t.Contains('-') || t.Contains('_') || t.Length >= 9))
            .OrderByDescending(t => t.Length)
            .FirstOrDefault();

        if (mpn != null)
            return "MPN:" + mpn.ToUpperInvariant();

        // Fallback: нормализованное название + категория (чтобы не слить разные категории)
        var norm = Regex.Replace(name.ToLowerInvariant(), @"[^a-zа-я0-9]+", "");
        return "N:" + categoryId + ":" + norm;
    }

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

    /// <summary>
    /// Грузит отфильтрованный набор, группирует одинаковые товары по ключу,
    /// сортирует группы (новые сверху) и страницует ПО ГРУППАМ.
    /// Каждая группа — список компонентов, отсортированный по цене (дешёвый первый).
    /// </summary>
    public async Task<(List<List<Component>> Groups, int TotalGroups)> GetGroupedPagedAsync(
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

        var all = await q.ToListAsync(ct);

        var grouped = all
            .GroupBy(c => ExtractGroupKey(c.Name, c.CategoryId))
            .Select(g => g.OrderBy(c => c.Price ?? decimal.MaxValue).ToList())
            .OrderByDescending(g => g.Max(c => c.CreatedAt))
            .ToList();

        var total = grouped.Count;
        var items = grouped.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return (items, total);
    }

    /// <summary>
    /// Все варианты товара (тот же артикул/название) во всех магазинах,
    /// отсортированные по цене. Для страницы товара — блок «Где купить».
    /// </summary>
    public async Task<List<Component>> GetGroupAsync(Component component, CancellationToken ct = default)
    {
        var key = ExtractGroupKey(component.Name, component.CategoryId);

        var candidates = await _db.Components
            .Include(c => c.Shop)
            .Include(c => c.Category)
            .Where(c => c.IsActive && c.CategoryId == component.CategoryId)
            .ToListAsync(ct);

        return candidates
            .Where(c => ExtractGroupKey(c.Name, c.CategoryId) == key)
            .OrderBy(c => c.Price ?? decimal.MaxValue)
            .ToList();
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
