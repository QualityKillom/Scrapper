using System.Diagnostics;
using Domain.Entities.ForLink;
using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkDtos;
using Infrastructure_Scrapper.Repositories.LinkEntities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using WebApplication1.Models;

namespace Web.Service;

public class PagesController : Controller
{
    private readonly LinkRepository _repo;
    private readonly HybridCache _cache;
    private readonly ILogger<PagesController> _logger;
    public PagesController(LinkRepository repo ,ILogger<PagesController> logger, HybridCache cache)
    {
        _logger = logger;
        _repo = repo;
        _cache = cache;
    }

    public IActionResult Main()
    {
        return View();
    }
    
    [HttpGet]
    [ResponseCache(Duration = 60, Location = ResponseCacheLocation.Any)]
    public async Task<IActionResult> AdminPanel()
    {
        var options = new HybridCacheEntryOptions
        {
            LocalCacheExpiration = TimeSpan.FromMinutes(5),
        };

        // Меняем List<Link> на List<LinkResponse>
        var links = await _cache.GetOrCreateAsync<List<LinkResponse>>(
            key: "all_links",
            factory: async ct => await _repo.GetLinksWebAsync(),
            options: new HybridCacheEntryOptions { LocalCacheExpiration = TimeSpan.FromMinutes(5) }
        );
    
        return View(links);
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