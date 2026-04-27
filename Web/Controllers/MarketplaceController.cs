using Domain.Entities.ForLink;
using Domain.Entities.Marketplace;
using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.Repositories.Marketplace;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Web.Identity.Entities;
using Web.Models.ViewModels.Marketplace;

namespace Web.Controllers;

public class MarketplaceController : Controller
{
    private readonly MarketplaceRepository _market;
    private readonly ServiceDbContext _db;
    private readonly UserManager<WebUser> _userManager;
    private readonly ILogger<MarketplaceController> _logger;

    public MarketplaceController(MarketplaceRepository market, ServiceDbContext db,
        UserManager<WebUser> userManager, ILogger<MarketplaceController> logger)
    {
        _market = market; _db = db; _userManager = userManager; _logger = logger;
    }

    // GET /Marketplace
    public async Task<IActionResult> Index(int page = 1, string? search = null)
    {
        const int pageSize = 12;
        var (listings, total) = await _market.GetListingsAsync(page, pageSize, ListingStatus.Active, search);

        var cards = new List<ListingCardViewModel>();
        foreach (var l in listings)
        {
            WebUser? seller = null;
            try { seller = await _userManager.FindByIdAsync(l.SellerId.ToString()); } catch { }
            cards.Add(new ListingCardViewModel
            {
                Listing      = l,
                SellerNick   = seller?.Nick ?? seller?.UserName ?? "Пользователь",
                SellerAvatar = seller?.Avatar,
            });
        }

        return View(new MarketplaceIndexViewModel
        {
            Listings      = cards,
            TotalListings = total,
            Page          = page,
            PageSize      = pageSize,
            Search        = search,
        });
    }

    // GET /Marketplace/Detail/{id}
    public async Task<IActionResult> Detail(Guid id)
    {
        var listing = await _market.GetListingAsync(id);
        if (listing == null) return NotFound();

        var currentUser = await _userManager.GetUserAsync(User);
        WebUser? seller = null;
        try { seller = await _userManager.FindByIdAsync(listing.SellerId.ToString()); } catch { }

        return View(new ListingDetailViewModel
        {
            Listing      = listing,
            SellerNick   = seller?.Nick ?? seller?.UserName ?? "Пользователь",
            SellerAvatar = seller?.Avatar,
            IsOwner      = currentUser?.Id == listing.SellerId,
        });
    }

    // GET /Marketplace/Create
    [Authorize]
    public async Task<IActionResult> Create()
    {
        var categories = await _db.Set<Category>().Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
        return View(new CreateListingViewModel { AllCategories = categories });
    }

    // POST /Marketplace/Create
    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        string title, string description, decimal price, string condition,
        string? phone, string? city, string? imageUrl,
        List<string> categoryNames, List<string> componentNames, List<string> componentUrls)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        var components = new List<(string, string, string?, Guid?)>();
        for (int i = 0; i < categoryNames.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(componentNames.ElementAtOrDefault(i))) continue;
            components.Add((
                categoryNames[i],
                componentNames[i],
                componentUrls.ElementAtOrDefault(i),
                null
            ));
        }

        try
        {
            var listing = await _market.CreateListingAsync(
                user.Id, title, description, price, condition, phone, city, imageUrl, components);
            TempData["SuccessMessage"] = "Объявление создано!";
            return RedirectToAction(nameof(Detail), new { id = listing.Id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating listing");
            TempData["ErrorMessage"] = "Ошибка при создании объявления.";
            var cats = await _db.Set<Category>().Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
            return View(new CreateListingViewModel { AllCategories = cats });
        }
    }

    // GET /Marketplace/MyListings
    [Authorize]
    public async Task<IActionResult> MyListings()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();
        var listings = await _market.GetUserListingsAsync(user.Id);
        return View(new MyListingsViewModel { Listings = listings });
    }

    // POST /Marketplace/MarkSold
    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkSold(Guid id)
    {
        var user = await _userManager.GetUserAsync(User);
        var listing = await _market.GetListingAsync(id);
        if (listing == null || listing.SellerId != user?.Id) return Forbid();
        await _market.UpdateStatusAsync(id, ListingStatus.Sold);
        TempData["SuccessMessage"] = "Объявление помечено как проданное.";
        return RedirectToAction(nameof(MyListings));
    }

    // POST /Marketplace/Delete
    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var user = await _userManager.GetUserAsync(User);
        var listing = await _market.GetListingAsync(id);
        if (listing == null || listing.SellerId != user?.Id) return Forbid();
        await _market.DeleteListingAsync(id);
        TempData["SuccessMessage"] = "Объявление удалено.";
        return RedirectToAction(nameof(MyListings));
    }

    // GET /Marketplace/SearchComponents?q=...
    public async Task<IActionResult> SearchComponents(string q)
    {
        if (string.IsNullOrWhiteSpace(q)) return Json(new List<object>());
        var components = await _db.Set<Component>()
            .Where(c => c.IsActive && c.Name.Contains(q))
            .Take(10)
            .Select(c => new { c.Id, c.Name, c.Price, Category = c.Category!.Name, c.Url })
            .ToListAsync();
        return Json(components);
    }
}
