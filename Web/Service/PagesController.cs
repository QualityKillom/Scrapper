using System.Diagnostics;
using Infrastructure.DAL;
using Microsoft.AspNetCore.Mvc;
using WebApplication1.Models;

namespace WebApplication1.Service;

public class PagesController : Controller
{
    private readonly ILogger<PagesController> _logger;
    private readonly ServiceDbContext _db;
    private readonly IHttpClientFactory _httpClientFactory;
    public PagesController(ILogger<PagesController> logger, ServiceDbContext db, IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        _db = db;
        _httpClientFactory = httpClientFactory;
    }

    public IActionResult Main()
    {
        return View();
    }
    
    public IActionResult AdminPanel()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}