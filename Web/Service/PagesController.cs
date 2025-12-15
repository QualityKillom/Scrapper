using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using WebApplication1.Models;

namespace Web.Service;

public class PagesController : Controller
{
    private readonly ILogger<PagesController> _logger;
    public PagesController(ILogger<PagesController> logger)
    {
        _logger = logger;
    }

    public IActionResult Main()
    {
        return View();
    }
    
    public IActionResult AdminPanel()
    {
        return View();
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
    public IActionResult Catalog()
    {
        return View();
    }
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}