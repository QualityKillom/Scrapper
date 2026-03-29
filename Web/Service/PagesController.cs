using System.Diagnostics;
using Domain.Entities.ForLink;
using Domain.Entities.Marketplace;
using Infrastructure_Scrapper.DAL;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Web.Models.ViewModels.Trends;
using WebApplication1.Models;

namespace Web.Service;

public class PagesController : Controller
{
    private readonly ILogger<PagesController> _logger;
    private readonly ServiceDbContext _db;

    public PagesController(ILogger<PagesController> logger, ServiceDbContext db)
    {
        _logger = logger;
        _db = db;
    }

    public IActionResult Main()   => View();
    public IActionResult BuilderPc() => View();
    public IActionResult Benchmarks() => View();
    public IActionResult AlreadyBuilds() => View();
    public IActionResult Forum()  => View();
    public IActionResult Guids()  => View();
    public IActionResult Products() => View();

    public async Task<IActionResult> Trends()
    {
        // Load all active components with category in one query
        var components = await _db.Set<Component>()
            .Include(c => c.Category)
            .Where(c => c.IsActive && c.Price != null)
            .Select(c => new
            {
                c.Id, c.Name, c.Price, c.Url,
                CategoryName = c.Category != null ? c.Category.Name : "Другое"
            })
            .ToListAsync();

        // Total + per-category stats
        var totalAll = await _db.Set<Component>().CountAsync(c => c.IsActive);
        var totalListings = await _db.Set<PcListing>().CountAsync(l => l.Status == ListingStatus.Active);

        var categoryStats = components
            .GroupBy(c => c.CategoryName)
            .Select(g => new CategoryStat
            {
                Name     = g.Key,
                Count    = g.Count(),
                AvgPrice = g.Average(c => c.Price),
                MinPrice = g.Min(c => c.Price),
                MaxPrice = g.Max(c => c.Price),
            })
            .OrderByDescending(s => s.Count)
            .Take(8)
            .ToList();

        // Helper: find matching category name (partial, case-insensitive)
        decimal? AvgFor(string keyword) =>
            components
                .Where(c => c.CategoryName.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                .Select(c => c.Price)
                .DefaultIfEmpty(null)
                .Average();

        // Top components: pick top 6 with lowest price that have a name & price
        var topComponents = components
            .OrderBy(c => c.Price)
            .DistinctBy(c => c.CategoryName)
            .Take(6)
            .Select(c => new TrendComponentRow
            {
                Id           = c.Id,
                Name         = c.Name,
                CategoryName = c.CategoryName,
                Price        = c.Price,
                Url          = c.Url,
            })
            .ToList();

        // Prices for chart (up to 30 CPU and GPU data points for chart)
        var cpuPrices = components
            .Where(c => c.CategoryName.Contains("процессор", StringComparison.OrdinalIgnoreCase)
                     || c.CategoryName.Contains("cpu", StringComparison.OrdinalIgnoreCase))
            .OrderBy(c => c.Price)
            .Select(c => c.Price!.Value)
            .Take(30)
            .ToList();

        var gpuPrices = components
            .Where(c => c.CategoryName.Contains("видеокарт", StringComparison.OrdinalIgnoreCase)
                     || c.CategoryName.Contains("gpu", StringComparison.OrdinalIgnoreCase))
            .OrderBy(c => c.Price)
            .Select(c => c.Price!.Value)
            .Take(30)
            .ToList();

        var vm = new TrendsViewModel
        {
            TotalComponents = totalAll,
            TotalListings   = totalListings,
            AvgCpuPrice     = AvgFor("процессор") ?? AvgFor("cpu"),
            AvgGpuPrice     = AvgFor("видеокарт") ?? AvgFor("gpu"),
            TopComponents   = topComponents,
            CategoryStats   = categoryStats,
            CpuPrices       = cpuPrices,
            GpuPrices       = gpuPrices,
        };

        return View(vm);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
        => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
