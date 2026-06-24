using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.Repositories.Components;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Web.Models.ViewModels.Products;

namespace Web.Controllers;

public class ProductsController : Controller
{
    private readonly ComponentRepository _componentRepo;
    private readonly ServiceDbContext _db;
    private readonly HybridCache _cache;

    public ProductsController(ComponentRepository componentRepo, ServiceDbContext db, HybridCache cache)
    {
        _componentRepo = componentRepo;
        _db = db;
        _cache = cache;
    }

    // GET /Products
    public async Task<IActionResult> Index(
        int page = 1, Guid? categoryId = null, Guid? shopId = null, string? search = null, string? tab = null)
    {
        const int pageSize = 24;

        // Переход с главной («Выбери компонент»): slug категории → categoryId
        if (categoryId is null && !string.IsNullOrWhiteSpace(tab))
        {
            var keywords = CategoryKeywords(tab);
            var matched = await _db.Set<Domain.Entities.ForLink.Category>()
                .Where(c => c.IsActive).ToListAsync();
            var hit = matched.FirstOrDefault(c =>
                keywords.Any(kw => c.Name.Contains(kw, StringComparison.OrdinalIgnoreCase)));
            if (hit != null) categoryId = hit.Id;
        }

        // Группируем одинаковые товары (один товар в нескольких магазинах) и страницуем по группам
        var (rawGroups, totalGroups) = await _componentRepo.GetGroupedPagedAsync(
            page, pageSize, categoryId, shopId, search, true);
        var groups = rawGroups.Select(BuildGroup).ToList();

        var allCategories = await _db.Set<Domain.Entities.ForLink.Category>()
            .Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
        var allShops = await _db.Set<Domain.Entities.ForLink.Shop>()
            .Where(s => s.IsActive).OrderBy(s => s.Name).ToListAsync();

        return View(new ProductsIndexViewModel
        {
            Groups           = groups,
            TotalComponents  = totalGroups,
            Page             = page,
            PageSize         = pageSize,
            FilterCategoryId = categoryId,
            FilterShopId     = shopId,
            FilterSearch     = search,
            AllCategories    = allCategories,
            AllShops         = allShops,
        });
    }

    // Собирает карточку-группу из списка одинаковых компонентов (отсортирован по цене)
    private static ProductGroup BuildGroup(List<Domain.Entities.ForLink.Component> comps)
    {
        var offers = comps.Select(c => new ProductOffer
        {
            ComponentId = c.Id,
            ShopName    = c.Shop?.Name ?? "—",
            Price       = c.Price,
            Url         = c.Url,
            Name        = c.Name,
        }).OrderBy(o => o.Price ?? decimal.MaxValue).ToList();

        var rep     = comps.OrderBy(c => c.Price ?? decimal.MaxValue).First();
        var display = comps.OrderBy(c => c.Name.Length).First().Name;
        var image   = comps.OrderBy(c => c.Price ?? decimal.MaxValue)
                           .Select(c => c.ImageUrl)
                           .FirstOrDefault(u => !string.IsNullOrEmpty(u));
        var prices  = comps.Where(c => c.Price.HasValue).Select(c => c.Price!.Value).ToList();

        return new ProductGroup
        {
            RepresentativeId = rep.Id,
            DisplayName      = display,
            ImageUrl         = image,
            Category         = rep.Category,
            MinPrice         = prices.Count > 0 ? prices.Min() : null,
            MaxPrice         = prices.Count > 0 ? prices.Max() : null,
            ShopCount        = offers.Select(o => o.ShopName).Distinct().Count(),
            Offers           = offers,
        };
    }

    // GET /Products/Detail/{id}
    public async Task<IActionResult> Detail(Guid id)
    {
        var component = await _componentRepo.GetAsync(id);
        if (component == null) return NotFound();

        var specs = _componentRepo.GetSpecs(component);

        // Все предложения этого же товара (тот же артикул) в разных магазинах
        var group  = await _componentRepo.GetGroupAsync(component);
        var offers = group.Select(c => new ProductOffer
        {
            ComponentId = c.Id,
            ShopName    = c.Shop?.Name ?? "—",
            Price       = c.Price,
            Url         = c.Url,
            Name        = c.Name,
        }).OrderBy(o => o.Price ?? decimal.MaxValue).ToList();

        // Похожие — из категории, исключая сам товар и его дубли-предложения
        var groupIds = group.Select(c => c.Id).ToHashSet();
        var related  = await _componentRepo.GetByCategoryAsync(component.CategoryId, 12);
        related = related.Where(c => !groupIds.Contains(c.Id)).Take(4).ToList();

        return View(new ProductDetailViewModel
        {
            Component         = component,
            Specs             = specs,
            Offers            = offers,
            RelatedComponents = related,
        });
    }

    // GET /Products/ByCategory?tab=cpu  (AJAX — builder)
    public async Task<IActionResult> ByCategory(string tab)
    {
        if (string.IsNullOrWhiteSpace(tab)) return Json(Array.Empty<ComponentTabDto>());

        var result = await _cache.GetOrCreateAsync<ComponentTabDto[]>(
            $"by_category:{tab}",
            async ct => await FetchByCategory(tab, ct),
            new HybridCacheEntryOptions { Expiration = TimeSpan.FromMinutes(10) });

        return Json(result);
    }

    // Map builder/main tab key → possible category name keywords (case-insensitive contains)
    internal static string[] CategoryKeywords(string tab) => tab.ToLowerInvariant() switch
    {
        "cpu"         => new[] { "cpu", "процессор", "processor" },
        "gpu"         => new[] { "gpu", "видеокарт", "video", "graphics" },
        "ram"         => new[] { "ram", "оператив", "память", "memory" },
        "mobo"        => new[] { "motherboard", "материнск", "mainboard" },
        "motherboard" => new[] { "motherboard", "материнск", "mainboard" },
        "storage"     => new[] { "ssd", "hdd", "накопитель", "storage", "диск" },
        "psu"         => new[] { "psu", "блок питания", "power supply", "блок" },
        "cooling"     => new[] { "cooling", "охлаждение", "кулер", "cooler" },
        "case"        => new[] { "case", "корпус", "chassis" },
        _             => new[] { tab }
    };

    internal async Task<ComponentTabDto[]> FetchByCategory(string tab, CancellationToken ct = default)
    {
        var keywords = CategoryKeywords(tab);

        // Find matching categories
        var allCategories = await _db.Set<Domain.Entities.ForLink.Category>()
            .Where(c => c.IsActive).ToListAsync(ct);

        var matchedIds = allCategories
            .Where(c => keywords.Any(kw =>
                c.Name.Contains(kw, StringComparison.OrdinalIgnoreCase)))
            .Select(c => c.Id)
            .ToList();

        if (matchedIds.Count == 0) return Array.Empty<ComponentTabDto>();

        var components = await _db.Components
            .Include(c => c.Shop)
            .Include(c => c.Category)
            .Where(c => c.IsActive && matchedIds.Contains(c.CategoryId))
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new ComponentTabDto(
                c.Id, c.Name, c.Price, c.ImageUrl,
                c.Shop != null ? c.Shop.Name : null,
                c.Category != null ? c.Category.Name : null,
                c.Url))
            .ToListAsync(ct);

        return components.ToArray();
    }

    // GET /Products/Search?q=...  (AJAX)
    public async Task<IActionResult> Search(string q)
    {
        if (string.IsNullOrWhiteSpace(q)) return Json(new List<object>());
        var results = await _componentRepo.SearchAsync(q, 10);
        return Json(results.Select(c => new
        {
            c.Id, c.Name, c.Price,
            Category = c.Category?.Name ?? "",
            Shop     = c.Shop?.Name ?? "",
            c.ImageUrl, c.Url,
        }));
    }
}

/// <summary>DTO for the builder's ByCategory AJAX endpoint. Must be named type for HybridCache serialization.</summary>
public sealed record ComponentTabDto(
    Guid     id,
    string   name,
    decimal? price,
    string?  imageUrl,
    string?  shop,
    string?  category,
    string?  url);
