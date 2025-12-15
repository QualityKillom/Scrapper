using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Web.Identity.Entities;
using Web.Models.Pages;

namespace Web.Service;

public class AccountAuthController : Controller
{
    private readonly UserManager<WebUser> _userManager;
    private readonly SignInManager<WebUser> _signInManager;

    public AccountAuthController(
        UserManager<WebUser> userManager,
        SignInManager<WebUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // =========================
    // REGISTER
    // =========================

    [HttpGet]
    public IActionResult Register() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = new WebUser
        {
            UserName = model.Email,
            Email = model.Email
        };

        var result = await _userManager.CreateAsync(user, model.Password);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        var createdUser = await _userManager.FindByEmailAsync(model.Email);

        if (createdUser == null)
        {
            ModelState.AddModelError("", "Ошибка: пользователь не был сохранён в базе данных");
            return View(model);
        }

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        await _signInManager.SignInAsync(user, false);
        return RedirectToAction("Main", "Pages");
    }

    // =========================
    // LOGIN
    // =========================

    [HttpGet]
    public IActionResult Login() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _signInManager.PasswordSignInAsync(
            model.Email,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: false);

        if (!result.Succeeded)
        {
            ModelState.AddModelError("", "Неверный логин или пароль");
            return View(model);
        }

        return RedirectToAction("Main", "Pages");
    }
}
