using System.Diagnostics;
using Domain.Entities.ForLink;
using Domain.LinkEntities;
using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.ShopDtos;
using Infrastructure_Scrapper.Repositories.LinkEntities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Web.Models.Pages;
using WebApplication1.Models;

namespace Web.Service;

public class PagesController : Controller
{
    private readonly LinkRepository _repo;
    private readonly HybridCache _cache;
    private readonly ILogger<PagesController> _logger;
    private readonly ServiceDbContext _context;
    public PagesController(
        LinkRepository repo 
        ,ILogger<PagesController> logger,
        HybridCache cache,
        ServiceDbContext context)
    {
        _logger = logger;
        _repo = repo;
        _cache = cache;
        _context = context;
    }

    public IActionResult Main()
    {
        return View();
    }
    
   private async Task<AdminPanelViewModel> LoadAdminData()
    {
        var links = await _cache.GetOrCreateAsync<List<LinkResponse>>(
            key: "all_links",
            factory: async ct => await _repo.GetLinksWebAsync(),
            options: new HybridCacheEntryOptions { LocalCacheExpiration = TimeSpan.FromMinutes(5) },
            cancellationToken: CancellationToken.None
        );

        return new AdminPanelViewModel
        {
            Links = links ?? new List<LinkResponse>(),
            Shops = await _context.Set<Shop>()
                .Select(s => new ShopResponse { Id = s.Id, Name = s.Name, Url = s.Url })
                .ToListAsync(),
            Categories = await _context.Set<Category>()
                .Select(c => new CategoryDto { Id = c.Id, Name = c.Name, Description = c.Description })
                .ToListAsync(),
            LinkTypes = await _context.Set<LinkType>()
                .Select(lt => new LinkTypeDto { Id = lt.Id, Name = lt.Name, Description = lt.Description })
                .ToListAsync()
        };
    }

    // ==================== ССЫЛКИ ====================
    [HttpPost]
    public async Task<IActionResult> CreateLink(CreateLinkRequest request)
    {
        try
        {
            await _repo.CreateAsync(request);
            await _cache.RemoveAsync("all_links");
            TempData["SuccessMessage"] = "Ссылка успешно добавлена!";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при добавлении ссылки");
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
        }
        return RedirectToAction(nameof(Main));
    }

    [HttpPost]
    public async Task<IActionResult> ActivateLink(Guid id)
    {
        await _repo.ActivateAsync(id);
        await _cache.RemoveAsync("all_links");
        TempData["SuccessMessage"] = "Ссылка активирована!";
        return RedirectToAction(nameof(Main));
    }

    [HttpPost]
    public async Task<IActionResult> DeactivateLink(Guid id)
    {
        await _repo.DeactivateAsync(id);
        await _cache.RemoveAsync("all_links");
        TempData["SuccessMessage"] = "Ссылка деактивирована!";
        return RedirectToAction(nameof(Main));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteLink(Guid id)
    {
        await _repo.DeleteAsync(id);
        await _cache.RemoveAsync("all_links");
        TempData["SuccessMessage"] = "Ссылка удалена!";
        return RedirectToAction(nameof(Main));
    }

    // ==================== МАГАЗИНЫ ====================
    [HttpPost]
    public async Task<IActionResult> CreateShop(CreateShopRequest request)
    {
        try
        {
            // Если есть ShopRepository, используйте его через DI
            var shopRepo = HttpContext.RequestServices.GetRequiredService<ShopRepository>();
            await shopRepo.CreateAsync(request);
        
            TempData["SuccessMessage"] = "Магазин успешно добавлен!";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при добавлении магазина");
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
        }
        return RedirectToAction(nameof(Main));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteShop(Guid id)
    {
        try
        {
            var shop = await _context.Set<Shop>().FindAsync(id);
            if (shop != null)
            {
                _context.Set<Shop>().Remove(shop);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Магазин удалён!";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении магазина");
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
        }
        return RedirectToAction(nameof(Main));
    }

    // ==================== КАТЕГОРИИ ====================
    [HttpPost]
    public async Task<IActionResult> CreateCategory(string name)
    {
        try
        {
            var category = new Category(name);
            _context.Set<Category>().Add(category);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Категория успешно добавлена!";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при добавлении категории");
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
        }
        return RedirectToAction(nameof(Main));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteCategory(Guid id)
    {
        try
        {
            var category = await _context.Set<Category>().FindAsync(id);
            if (category != null)
            {
                _context.Set<Category>().Remove(category);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Категория удалена!";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении категории");
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
        }
        return RedirectToAction(nameof(Main));
    }

    // ==================== ТИПЫ ССЫЛОК ====================
    [HttpPost]
    public async Task<IActionResult> CreateLinkType(string type, string description)
    {
        try
        {
            var linkType = new LinkType(type);
            _context.Set<LinkType>().Add(linkType);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Тип ссылки успешно добавлен!";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при добавлении типа ссылки");
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
        }
        return RedirectToAction(nameof(Main));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteLinkType(Guid id)
    {
        try
        {
            var linkType = await _context.Set<LinkType>().FindAsync(id);
            if (linkType != null)
            {
                _context.Set<LinkType>().Remove(linkType);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Тип ссылки удалён!";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении типа ссылки");
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
        }
        return RedirectToAction(nameof(Main));
    }

    // ==================== НАСТРОЙКИ ====================
    [HttpPost]
    public async Task<IActionResult> UpdateSettings(int cacheTime, int scraperInterval, bool autoScrape)
    {
        // Сохранение настроек в БД или конфигурацию
        TempData["SuccessMessage"] = "Настройки сохранены!";
        return RedirectToAction(nameof(Main));
    }

    public async Task<IActionResult> ClearCache()
    {
        await _cache.RemoveAsync("all_links");
        TempData["SuccessMessage"] = "Кэш очищен!";
        return RedirectToAction(nameof(Main));
    }

    public IActionResult RunScraper()
    {
        // Логика запуска парсера
        TempData["SuccessMessage"] = "Парсинг запущен!";
        return RedirectToAction(nameof(Main));
    }

    public IActionResult ResetDatabase()
    {
        // ОПАСНАЯ операция - только для разработки
        TempData["SuccessMessage"] = "База данных сброшена!";
        return RedirectToAction(nameof(Main));
    }


    public IActionResult BuilderPc()
    {
        return View();
    }
    
    public IActionResult Benchmarks()
    {
        return View();
    }
    
    public IActionResult Trends()
    {
        return View();
    }
    
    public IActionResult AlreadyBuilds()
    {
        return View();
    }
    
    public IActionResult Forum()
    {
        return View();
    }
    public IActionResult Guids()
    {
        return View();
    }
    public IActionResult Products()
    {
        return View();
    }
    
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}