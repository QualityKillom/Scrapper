using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using WebApplication1.Models;

namespace WebApplication1.Controllers;

public class AccountAuthController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public AccountAuthController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Login()
    {
        return View();

    }

    public IActionResult Register()
    {
        return View();
    }
}