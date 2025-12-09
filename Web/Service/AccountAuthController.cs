using Microsoft.AspNetCore.Mvc;

namespace Web.Service;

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