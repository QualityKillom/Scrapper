using System.Diagnostics;
using Contracts.CategoryDtos;
using Contracts.LinkDtos;
using Contracts.LinkTypeDtos;
using Contracts.SettingDtos;
using Contracts.ShopDtos;
using FluentValidation;
using Domain.Entities.ForLink;
using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.Repositories.LinkEntities;
using Infrastructure_Scrapper.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.Extensions.Caching.Hybrid;
using Web.Models.Pages;
using WebApplication1.Models;

namespace Web.Service;

[Authorize(Roles = "Admin")]
public class AdminPageController : Controller
{
    private readonly LinkRepository _linkRepo;
    private readonly HybridCache _cache;
    private readonly ILogger<AdminPageController> _logger;
    private readonly ServiceDbContext _context;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ScraperCancellation _scraperCancellation;
    private readonly IValidator<CreateShopRequest> _shopValidator;
    private readonly IValidator<CreateCategoryRequest> _categoryValidator;
    private readonly IValidator<CreateLinkTypeRequest> _linkTypeValidator;
    private readonly IValidator<CreateSettingRequest> _settingValidator;
    private readonly IValidator<CreateLinkRequest> _linkValidator;

    public AdminPageController(
        LinkRepository linkRepo,
        ILogger<AdminPageController> logger,
        HybridCache cache,
        ServiceDbContext context,
        IServiceScopeFactory scopeFactory,
        ScraperCancellation scraperCancellation,
        IValidator<CreateShopRequest> shopValidator,
        IValidator<CreateCategoryRequest> categoryValidator,
        IValidator<CreateLinkTypeRequest> linkTypeValidator,
        IValidator<CreateSettingRequest> settingValidator,
        IValidator<CreateLinkRequest> linkValidator)
    {
        _logger = logger;
        _linkRepo = linkRepo;
        _cache = cache;
        _context = context;
        _scopeFactory = scopeFactory;
        _scraperCancellation = scraperCancellation;
        _shopValidator = shopValidator;
        _categoryValidator = categoryValidator;
        _linkTypeValidator = linkTypeValidator;
        _settingValidator = settingValidator;
        _linkValidator = linkValidator;
    }

    // ==================== ГЛАВНАЯ СТРАНИЦА ====================
    public async Task<IActionResult> AdminPanel(
        int    page           = 1,
        int    pageSize       = 25,
        Guid?  filterShopId     = null,
        Guid?  filterCategoryId = null,
        Guid?  filterLinkTypeId = null,
        bool?  filterIsActive   = null,
        string? filterSearch    = null)
    {
        var model = await LoadAdminData(page, pageSize,
            filterShopId, filterCategoryId, filterLinkTypeId, filterIsActive, filterSearch);
        return View(model);
    }

    private async Task<AdminPanelViewModel> LoadAdminData(
        int     page           = 1,
        int     pageSize       = 25,
        Guid?   filterShopId     = null,
        Guid?   filterCategoryId = null,
        Guid?   filterLinkTypeId = null,
        bool?   filterIsActive   = null,
        string? filterSearch     = null)
    {
        var (links, total) = await _linkRepo.GetLinksWebPagedAsync(
            page, pageSize,
            filterShopId, filterCategoryId, filterLinkTypeId, filterIsActive, filterSearch);

        return new AdminPanelViewModel
        {
            Links      = links,
            TotalLinks = total,
            Page       = page,
            PageSize   = pageSize,
            FilterShopId     = filterShopId,
            FilterCategoryId = filterCategoryId,
            FilterLinkTypeId = filterLinkTypeId,
            FilterIsActive   = filterIsActive,
            FilterSearch     = filterSearch,

            Shops = await _context.Set<Shop>()
                .Select(s => new ShopResponseWeb(s.Id, s.Name, s.Domain, s.IsActive))
                .ToListAsync(),

            Categories = await _context.Set<Category>()
                .Include(s => s.Setting)
                .Select(c => new CategoryResponseWeb(c.Id, c.Name, c.IsActive, c.Setting.Pattern))
                .ToListAsync(),

            LinkTypes = await _context.Set<LinkType>()
                .Select(lt => new LinkTypeResponseWeb(lt.Id, lt.Type, lt.IsActive))
                .ToListAsync(),

            Settings = await _context.Set<Setting>()
                .Select(s => new SettingResponseWeb(s.Id, s.Pattern, s.IsActive))
                .ToListAsync()
        };
    }

    // ==================== ССЫЛКИ ====================
    [HttpPost]
    public async Task<IActionResult> CreateLink(CreateLinkRequest request)
    {
        var validation = await _linkValidator.ValidateAsync(request);
        if (!validation.IsValid)
        {
            TempData["ErrorMessage"] = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(AdminPanel));
        }

        try
        {
            await _linkRepo.CreateAsync(request);
            await _cache.RemoveAsync("all_links");
            TempData["SuccessMessage"] = "Ссылка успешно добавлена!";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при добавлении ссылки");
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }

    [HttpPost]
    public async Task<IActionResult> ActivateLink(Guid id)
    {
        try
        {
            await _linkRepo.ActivateAsync(id);
            await _cache.RemoveAsync("all_links");
            TempData["SuccessMessage"] = "Ссылка активирована!";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка");
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }

    [HttpPost]
    public async Task<IActionResult> DeactivateLink(Guid id)
    {
        try
        {
            await _linkRepo.DeactivateAsync(id);
            await _cache.RemoveAsync("all_links");
            TempData["SuccessMessage"] = "Ссылка деактивирована!";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка");
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteLink(Guid id)
    {
        try
        {
            await _linkRepo.DeleteAsync(id);
            await _cache.RemoveAsync("all_links");
            TempData["SuccessMessage"] = "Ссылка удалена!";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка");
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }

    // ==================== МАГАЗИНЫ ====================
    [HttpPost]
    public async Task<IActionResult> CreateShop(string name, string domain)
    {
        var validation = await _shopValidator.ValidateAsync(new CreateShopRequest(name, domain));
        if (!validation.IsValid)
        {
            TempData["ErrorMessage"] = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(AdminPanel));
        }

        try
        {
            var shop = new Shop(name, domain);
            _context.Set<Shop>().Add(shop);
            await _context.SaveChangesAsync();
            
            TempData["SuccessMessage"] = "Магазин успешно добавлен!";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при добавлении магазина");
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }

    [HttpPost]
    public async Task<IActionResult> ActivateShop(Guid id)
    {
        try
        {
            var shop = await _context.Set<Shop>().FindAsync(id);
            if (shop != null)
            {
                shop.Activate();
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Магазин активирован!";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка");
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }

    [HttpPost]
    public async Task<IActionResult> DeactivateShop(Guid id)
    {
        try
        {
            var shop = await _context.Set<Shop>().FindAsync(id);
            if (shop != null)
            {
                shop.Deactivate();
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Магазин деактивирован!";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка");
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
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
            _logger.LogError(ex, "Ошибка");
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }

    // ==================== КАТЕГОРИИ ====================
    [HttpPost]
    public async Task<IActionResult> CreateCategory(string name, Guid settingId)
    {
        var validation = await _categoryValidator.ValidateAsync(new CreateCategoryRequest(name, ""));
        if (!validation.IsValid)
        {
            TempData["ErrorMessage"] = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(AdminPanel));
        }

        try
        {
            var category = new Category(name, settingId);
            _context.Set<Category>().Add(category);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Категория успешно добавлена!";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при добавлении категории");
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }

    [HttpPost]
    public async Task<IActionResult> ActivateCategory(Guid id)
    {
        try
        {
            var category = await _context.Set<Category>().FindAsync(id);
            if (category != null)
            {
                category.Activate();
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Категория активирована!";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка");
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }

    [HttpPost]
    public async Task<IActionResult> DeactivateCategory(Guid id)
    {
        try
        {
            var category = await _context.Set<Category>().FindAsync(id);
            if (category != null)
            {
                category.Deactivate();
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Категория деактивирована!";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка");
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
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
            _logger.LogError(ex, "Ошибка");
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }

    // ==================== ТИПЫ ССЫЛОК ====================
    [HttpPost]
    public async Task<IActionResult> CreateLinkType(string type)
    {
        var validation = await _linkTypeValidator.ValidateAsync(new CreateLinkTypeRequest(type));
        if (!validation.IsValid)
        {
            TempData["ErrorMessage"] = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(AdminPanel));
        }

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
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }

    [HttpPost]
    public async Task<IActionResult> ActivateLinkType(Guid id)
    {
        try
        {
            var linkType = await _context.Set<LinkType>().FindAsync(id);
            if (linkType != null)
            {
                linkType.Activate();
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Тип ссылки активирован!";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка");
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }

    [HttpPost]
    public async Task<IActionResult> DeactivateLinkType(Guid id)
    {
        try
        {
            var linkType = await _context.Set<LinkType>().FindAsync(id);
            if (linkType != null)
            {
                linkType.Deactivate();
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Тип ссылки деактивирован!";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка");
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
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
            _logger.LogError(ex, "Ошибка");
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }
      // ==================== Pattern ====================
    [HttpPost]
    public async Task<IActionResult> CreatePattern(string pattern)
    {
        var validation = await _settingValidator.ValidateAsync(new CreateSettingRequest(pattern));
        if (!validation.IsValid)
        {
            TempData["ErrorMessage"] = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
            return RedirectToAction(nameof(AdminPanel));
        }

        try
        {
            var setting = new Setting(pattern);
            _context.Set<Setting>().Add(setting);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Паттерн успешно добавлен!";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при добавлении паттерн");
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }

    [HttpPost]
    public async Task<IActionResult> ActivatePatern(Guid id)
    {
        try
        {
            var setting = await _context.Set<Setting>().FindAsync(id);
            if (setting != null)
            {
                setting.Activate();
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Паттерн активирован!";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка");
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }

    [HttpPost]
    public async Task<IActionResult> DeactivatePattern(Guid id)
    {
        try
        {
            var linkType = await _context.Set<Setting>().FindAsync(id);
            if (linkType != null)
            {
                linkType.Deactivate();
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Паттерн деактивирован!";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка");
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }

    [HttpPost]
    public async Task<IActionResult> DeletePattern(Guid id)
    {
        try
        {
            var setting = await _context.Set<Setting>().FindAsync(id);
            if (setting != null)
            {
                _context.Set<Setting>().Remove(setting);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Паттерн удалён!";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка");
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }

    // ==================== НАСТРОЙКИ ====================
    [HttpPost]
    public async Task<IActionResult> ClearCache()
    {
        await _cache.RemoveAsync("all_links");
        TempData["SuccessMessage"] = "Кэш очищен!";
        return RedirectToAction(nameof(AdminPanel));
    }
    
    // ==================== SEED DATA ====================
    [HttpPost]
    public async Task<IActionResult> SeedData()
    {
        try
        {
            await Infrastructure_Scrapper.Services.DataSeeder.SeedAsync(_context);
            await _cache.RemoveAsync("all_links");
            TempData["SuccessMessage"] = "Данные успешно загружены!";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SeedData failed");
            TempData["ErrorMessage"] = $"Ошибка: {ex.InnerException?.Message ?? ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }

    // ==================== СКРАПЕР ====================

    /// <summary>
    /// Запускает скрапинг одного Link (категорийный URL → товары → характеристики).
    /// </summary>
    [HttpPost]
    public IActionResult ScrapeLink(Guid linkId)
    {
        if (_scraperCancellation.IsScraping)
        {
            TempData["ErrorMessage"] = "Парсинг уже запущен. Дождитесь завершения или остановите.";
            return RedirectToAction(nameof(AdminPanel));
        }

        _scraperCancellation.Start();
        _ = RunInBackground(async (scraper, ct) =>
        {
            var result = await scraper.ScrapeAsync(linkId, ct);
            return result;
        });

        TempData["SuccessMessage"] = "Парсинг запущен в фоне. Обновите страницу чтобы видеть прогресс.";
        return RedirectToAction(nameof(AdminPanel));
    }

    [HttpPost]
    public IActionResult ScrapeAll()
    {
        if (_scraperCancellation.IsScraping)
        {
            TempData["ErrorMessage"] = "Парсинг уже запущен. Дождитесь завершения или остановите.";
            return RedirectToAction(nameof(AdminPanel));
        }

        _scraperCancellation.Start();
        _ = RunInBackground(async (scraper, ct) =>
        {
            var result = await scraper.ScrapeAllActiveAsync(ct);
            return result;
        });

        TempData["SuccessMessage"] = "Парсинг всех активных ссылок запущен в фоне.";
        return RedirectToAction(nameof(AdminPanel));
    }

    [HttpPost]
    public async Task<IActionResult> BulkAction(string action, List<Guid> ids)
    {
        if (ids == null || ids.Count == 0)
        {
            TempData["ErrorMessage"] = "Не выбрано ни одной ссылки.";
            return RedirectToAction(nameof(AdminPanel));
        }

        switch (action)
        {
            case "activate":
                await _context.Set<Link>()
                    .Where(l => ids.Contains(l.Id))
                    .ExecuteUpdateAsync(s => s.SetProperty(l => l.IsActive, true)
                                              .SetProperty(l => l.UpdatedAt, DateTime.UtcNow));
                TempData["SuccessMessage"] = $"Активировано {ids.Count} ссылок.";
                break;

            case "deactivate":
                await _context.Set<Link>()
                    .Where(l => ids.Contains(l.Id))
                    .ExecuteUpdateAsync(s => s.SetProperty(l => l.IsActive, false)
                                              .SetProperty(l => l.UpdatedAt, DateTime.UtcNow));
                TempData["SuccessMessage"] = $"Деактивировано {ids.Count} ссылок.";
                break;

            case "delete":
                await _context.Set<Link>()
                    .Where(l => ids.Contains(l.Id))
                    .ExecuteDeleteAsync();
                TempData["SuccessMessage"] = $"Удалено {ids.Count} ссылок.";
                break;

            default:
                TempData["ErrorMessage"] = "Неизвестное действие.";
                break;
        }

        await _cache.RemoveAsync("all_links");
        return RedirectToAction(nameof(AdminPanel));
    }

    [HttpPost]
    public IActionResult ScrapeSpecs()
    {
        if (_scraperCancellation.IsScraping)
        {
            TempData["ErrorMessage"] = "Парсинг уже запущен. Дождитесь завершения или остановите.";
            return RedirectToAction(nameof(AdminPanel));
        }

        _scraperCancellation.Start();
        _ = RunInBackground(async (scraper, ct) =>
        {
            var result = await scraper.ScrapeSpecsAsync(ct);
            return result;
        });

        TempData["SuccessMessage"] = "Скрапинг характеристик запущен в фоне.";
        return RedirectToAction(nameof(AdminPanel));
    }

    [HttpPost]
    public IActionResult StopScraping()
    {
        _scraperCancellation.Stop();
        TempData["SuccessMessage"] = "Сигнал остановки отправлен.";
        return RedirectToAction(nameof(AdminPanel));
    }

    /// <summary>
    /// Единый endpoint очистки ссылок.
    /// mode: "invalid" | "products" | "shop" | "category" | "all"
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CleanupLinks(
        string mode,
        Guid?  shopId     = null,
        Guid?  categoryId = null,
        Guid?  linkTypeId = null)
    {
        IQueryable<Link> query = _context.Set<Link>();
        string label;

        switch (mode)
        {
            case "invalid":
                var all = await _context.Set<Link>().ToListAsync();
                var invalid = all.Where(l =>
                {
                    if (string.IsNullOrWhiteSpace(l.Url)) return true;
                    if (!Uri.TryCreate(l.Url, UriKind.Absolute, out var u)) return true;
                    return (u.Scheme != "http" && u.Scheme != "https") || !u.Host.Contains('.');
                }).ToList();
                _context.Set<Link>().RemoveRange(invalid);
                await _context.SaveChangesAsync();
                await _cache.RemoveAsync("all_links");
                TempData["SuccessMessage"] = $"Удалено {invalid.Count} сломанных ссылок.";
                return RedirectToAction(nameof(AdminPanel));

            case "products":
                var pt = await _context.Set<LinkType>().FirstOrDefaultAsync(lt => lt.Type == "ProductPage");
                if (pt != null)
                    query = query.Where(l => l.LinkTypeId == pt.Id);
                label = "ProductPage";
                break;

            case "shop":
                if (shopId == null) { TempData["ErrorMessage"] = "Не выбран магазин."; return RedirectToAction(nameof(AdminPanel)); }
                query = query.Where(l => l.ShopId == shopId);
                label = "по магазину";
                break;

            case "category":
                if (categoryId == null) { TempData["ErrorMessage"] = "Не выбрана категория."; return RedirectToAction(nameof(AdminPanel)); }
                query = query.Where(l => l.CategoryId == categoryId);
                label = "по категории";
                break;

            case "linktype":
                if (linkTypeId == null) { TempData["ErrorMessage"] = "Не выбран тип."; return RedirectToAction(nameof(AdminPanel)); }
                query = query.Where(l => l.LinkTypeId == linkTypeId);
                label = "по типу";
                break;

            case "all":
                label = "всех";
                break;

            default:
                TempData["ErrorMessage"] = "Неизвестный режим очистки.";
                return RedirectToAction(nameof(AdminPanel));
        }

        var count = await query.CountAsync();
        await query.ExecuteDeleteAsync();
        await _cache.RemoveAsync("all_links");
        TempData["SuccessMessage"] = $"Удалено {count} ссылок ({label}).";
        return RedirectToAction(nameof(AdminPanel));
    }

    private Task RunInBackground(Func<IScraperService, CancellationToken, Task<ScraperResult>> work)
    {
        var ct = _scraperCancellation.Token;
        return Task.Run(async () =>
        {
            try
            {
                using var scope   = _scopeFactory.CreateScope();
                var scraper       = scope.ServiceProvider.GetRequiredService<IScraperService>();
                var cache         = scope.ServiceProvider.GetRequiredService<HybridCache>();
                var result        = await work(scraper, ct);
                var msg           = $"Готово: найдено {result.ProductUrlsFound} URL, " +
                                    $"сохранено {result.ProductsScraped}, пропущено {result.Skipped}.";
                if (result.Errors.Count > 0)
                    msg += $" Ошибок: {result.Errors.Count}.";
                _scraperCancellation.Complete(msg);
                await cache.RemoveAsync("all_links");
            }
            catch (OperationCanceledException)
            {
                _scraperCancellation.Complete("Парсинг остановлен вручную.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Background scrape failed");
                _scraperCancellation.Complete($"Ошибка: {ex.Message}");
            }
        });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}