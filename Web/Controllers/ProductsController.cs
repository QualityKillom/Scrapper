using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.Repositories.Components;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Web.Models.ViewModels.Products;

namespace Web.Controllers;

public class ProductsController : Controller
{
    private readonly ComponentRepository _componentRepo;
    private readonly ServiceDbContext _db;

    public ProductsController(ComponentRepository componentRepo, ServiceDbContext db)
    {
        _componentRepo = componentRepo;
        _db = db;
    }

    // GET /Products
    public async Task<IActionResult> Index(
        int page = 1, Guid? categoryId = null, Guid? shopId = null, string? search = null)
    {
        const int pageSize = 24;
        var (components, total) = await _componentRepo.GetPagedAsync(page, pageSize, categoryId, shopId, search, true);

        var allCategories = await _db.Set<Domain.Entities.ForLink.Category>()
            .Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
        var allShops = await _db.Set<Domain.Entities.ForLink.Shop>()
            .Where(s => s.IsActive).OrderBy(s => s.Name).ToListAsync();

        return View(new ProductsIndexViewModel
        {
            Components       = components,
            TotalComponents  = total,
            Page             = page,
            PageSize         = pageSize,
            FilterCategoryId = categoryId,
            FilterShopId     = shopId,
            FilterSearch     = search,
            AllCategories    = allCategories,
            AllShops         = allShops,
        });
    }

    // GET /Products/Detail/{id}
    public async Task<IActionResult> Detail(Guid id)
    {
        var component = await _componentRepo.GetAsync(id);
        if (component == null) return NotFound();

        var specs = _componentRepo.GetSpecs(component);
        var related = await _componentRepo.GetByCategoryAsync(component.CategoryId, 8);
        related = related.Where(c => c.Id != id).Take(4).ToList();

        return View(new ProductDetailViewModel
        {
            Component        = component,
            Specs            = specs,
            RelatedComponents = related,
        });
    }

    // GET /Products/ByCategory?tab=cpu  (AJAX — builder)
    public async Task<IActionResult> ByCategory(string tab)
    {
        if (string.IsNullOrWhiteSpace(tab)) return Json(Array.Empty<object>());

        // Map builder tab key → possible category name keywords (case-insensitive contains)
        var keywords = tab.ToLowerInvariant() switch
        {
            "cpu"         => new[] { "cpu", "процессор", "processor" },
            "gpu"         => new[] { "gpu", "видеокарт", "video", "graphics" },
            "ram"         => new[] { "ram", "оператив", "память", "memory" },
            "motherboard" => new[] { "motherboard", "материнск", "mainboard" },
            "storage"     => new[] { "ssd", "hdd", "накопитель", "storage", "диск" },
            "psu"         => new[] { "psu", "блок питания", "power supply", "блок" },
            "cooling"     => new[] { "cooling", "охлаждение", "кулер", "cooler" },
            "case"        => new[] { "case", "корпус", "chassis" },
            _             => new[] { tab }
        };

        // Find matching categories
        var allCategories = await _db.Set<Domain.Entities.ForLink.Category>()
            .Where(c => c.IsActive).ToListAsync();

        var matchedIds = allCategories
            .Where(c => keywords.Any(kw =>
                c.Name.Contains(kw, StringComparison.OrdinalIgnoreCase)))
            .Select(c => c.Id)
            .ToList();

        if (matchedIds.Count == 0) return Json(Array.Empty<object>());

        var components = await _db.Components
            .Include(c => c.Shop)
            .Include(c => c.Category)
            .Where(c => c.IsActive && matchedIds.Contains(c.CategoryId))
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new
            {
                id       = c.Id,
                name     = c.Name,
                price    = c.Price,
                imageUrl = c.ImageUrl,
                shop     = c.Shop != null ? c.Shop.Name : null,
                category = c.Category != null ? c.Category.Name : null,
                url      = c.Url,
            })
            .ToListAsync();

        return Json(components);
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
