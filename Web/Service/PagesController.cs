using System.Diagnostics;
using Infrastructure.DAL;
using Microsoft.AspNetCore.Mvc;
using WebApplication1.Models;

namespace WebApplication1.Service;

public class PagesController : Controller
{
    private readonly ILogger<PagesController> _logger;
    private readonly UsersDbContext _usersDb;
    public PagesController(ILogger<PagesController> logger, UsersDbContext userDb)
    {
        _logger = logger;
        _usersDb = userDb;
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