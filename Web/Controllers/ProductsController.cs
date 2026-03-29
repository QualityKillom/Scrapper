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
