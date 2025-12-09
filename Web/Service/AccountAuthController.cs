using Microsoft.AspNetCore.Mvc;
using Web.Service;

namespace WebApplication1.Views.Pages;

public class AccountAuthController : Controller
{
    private readonly ILogger<PagesController> _logger;

    public AccountAuthController(ILogger<PagesController> logger)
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