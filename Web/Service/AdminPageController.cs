using System.Diagnostics;
using Domain.Entities.ForLink;
using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.ShopDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.CategotyDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkTypeDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.SettingDtos;
using Infrastructure_Scrapper.Repositories.LinkEntities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.Extensions.Caching.Hybrid;
using ServiceScrapper.Controller;
using Web.Models.Pages;
using WebApplication1.Models;

namespace Web.Service;

public class AdminPageController : Controller
{
    private readonly LinkRepository _linkRepo;
    private readonly ShopRepository _shopRepo;
    private readonly HybridCache _cache;
    private readonly ILogger<AdminPageController> _logger;
    private readonly ServiceDbContext _context;
    private readonly ParsingService _parsingService;
    public AdminPageController(
        LinkRepository linkRepo,
        ShopRepository shopRepo,
        ILogger<AdminPageController> logger,
        HybridCache cache,
        ServiceDbContext context)
    {
        _logger = logger;
        _linkRepo = linkRepo;
        _shopRepo = shopRepo;
        _cache = cache;
        _context = context;
    }

    // ==================== ГЛАВНАЯ СТРАНИЦА ====================
    public async Task<IActionResult> AdminPanel()
    {
        var model = await LoadAdminData();
        return View(model);
    }
    [HttpPost]
    public async Task<IActionResult> RunParsing()
    {
        await _parsingService.ParseAndSaveComponentsAsync();
        TempData["SuccessMessage"] = "Парсинг завершён!";
        return RedirectToAction("AdminPanel");
    }
    private async Task<AdminPanelViewModel> LoadAdminData()
    {
        var links = await _cache.GetOrCreateAsync<List<LinkResponse>>(
            key: "all_links",
            factory: async ct => await _linkRepo.GetLinksWebAsync(),
            options: new HybridCacheEntryOptions { LocalCacheExpiration = TimeSpan.FromMinutes(5) },
            cancellationToken: CancellationToken.None
        );

        return new AdminPanelViewModel
        {
            Links = links ?? new List<LinkResponse>(),
            
            Shops = await _context.Set<Shop>()
                .Include(s => s.Setting)
                .Select(s => new ShopResponseWeb(
                    s.Id,
                    s.Setting != null
                        ? new SettingResponseWeb(
                            s.Setting.Id,
                            s.Setting.Pattern,
                            s.Setting.IsActive
                        )
                        : null,
                    s.Name,
                    s.Domain,
                    s.IsActive,
                    s.CreatedAt,
                    s.UpdatedAt
                ))
                .ToListAsync(),
            
            Categories = await _context.Set<Category>()
                .Select(c => new CategoryResponseWeb(
                    c.Id,
                    c.Name,
                    c.IsActive
                ))
                .ToListAsync(),
            
            LinkTypes = await _context.Set<LinkType>()
                .Select(lt => new LinkTypeResponseWeb(
                    lt.Id,
                    lt.Type,
                    lt.IsActive
                ))
                .ToListAsync(),
            
            Settings = await _context.Set<Setting>()
                .Select(s => new SettingResponseWeb(
                    s.Id,
                    s.Pattern,
                    s.IsActive
                ))
                .ToListAsync()
        };
    }

    // ==================== ССЫЛКИ ====================
    [HttpPost]
    public async Task<IActionResult> CreateLink(CreateLinkRequest request)
    {
        try
        {
            await _linkRepo.CreateAsync(request);
            await _cache.RemoveAsync("all_links");
            TempData["SuccessMessage"] = "Ссылка успешно добавлена!";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при добавлении ссылки");
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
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
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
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
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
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
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }

    // ==================== МАГАЗИНЫ ====================
    [HttpPost]
    public async Task<IActionResult> CreateShop(string Name, string Domain, Guid? SettingId)
    {
        try
        {
            var request = new CreateShopRequest(Name, Domain, SettingId);
            await _shopRepo.CreateAsync(request);
        
            TempData["SuccessMessage"] = "Магазин успешно добавлен!";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при добавлении магазина");
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }

    [HttpPost]
    public async Task<IActionResult> UpdateShop(Guid Id, string Name, string Domain, Guid? SettingId)
    {
        try
        {
            var shop = await _shopRepo.GetByIdAsync(Id);
            if (shop == null)
            {
                TempData["ErrorMessage"] = "Магазин не найден.";
                return RedirectToAction("AdminPanel");
            }

            shop.SetName(Name);
            shop.SetDomain(Domain);

            if (SettingId.HasValue && shop.SettingId != SettingId.Value)
            {
                var newSetting = await _context.Set<Setting>().FindAsync(SettingId.Value);
                if (newSetting == null)
                {
                    throw new ArgumentException("Setting not found");
                }

                if (shop.Setting != null)
                {
                    shop.Setting.RemoveShop(shop);
                }

                shop.SetSetting(newSetting);
                newSetting.AddShop(shop);
            }
            else if (!SettingId.HasValue)
            {
                if (shop.Setting != null)
                {
                    shop.Setting.RemoveShop(shop);
                }
                shop.SetSetting(null);
            }

            await _shopRepo.UpdateAsync(shop);

            TempData["SuccessMessage"] = "Магазин успешно обновлен.";
            return RedirectToAction("AdminPanel");
        }
        catch (Exception ex)
        {
            TempData["ErrorMessage"] = $"Ошибка при обновлении магазина: {ex.Message}";
            return RedirectToAction("AdminPanel");
        }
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
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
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
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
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
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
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
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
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
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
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
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }

    // ==================== ТИПЫ ССЫЛОК ====================
    [HttpPost]
    public async Task<IActionResult> CreateLinkType(string type)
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
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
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
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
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
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
        }
        return RedirectToAction(nameof(AdminPanel));
    }
      // ==================== Pattern ====================
    [HttpPost]
    public async Task<IActionResult> CreatePattern(string pattern)
    {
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
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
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
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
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
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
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
            TempData["ErrorMessage"] = $"Ошибка: {ex.Message}";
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
    
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}