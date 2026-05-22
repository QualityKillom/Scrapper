using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Web.Identity.Entities;
using Web.Models.Pages;

namespace Web.Service;

public class AccountAuthController : Controller
{
    private readonly UserManager<WebUser> _userManager;
    private readonly SignInManager<WebUser> _signInManager;
    private readonly IConfiguration _config;

    public AccountAuthController(
        UserManager<WebUser> userManager,
        SignInManager<WebUser> signInManager,
        IConfiguration config)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _config = config;
    }

    // ─────────────────────────────────────────────────────────────
    // REGISTER
    // ─────────────────────────────────────────────────────────────
    [HttpGet]
    public IActionResult Register() =>
        User.Identity?.IsAuthenticated == true ? RedirectToAction(nameof(Profile)) : View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = new WebUser
        {
            UserName = model.Email,
            Email    = model.Email,
            Nick     = model.Name
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors)
                ModelState.AddModelError("", e.Description);
            return View(model);
        }

        await _signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToAction(nameof(Profile));
    }

    // ─────────────────────────────────────────────────────────────
    // LOGIN
    // ─────────────────────────────────────────────────────────────
    [HttpGet]
    public IActionResult Login() =>
        User.Identity?.IsAuthenticated == true ? RedirectToAction(nameof(Profile)) : View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user != null && !await _userManager.HasPasswordAsync(user))
        {
            ModelState.AddModelError("", "Вы зарегистрированы через Google. Используйте кнопку «Войти через Google».");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(
            model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);

        if (!result.Succeeded)
        {
            ModelState.AddModelError("", "Неверный логин или пароль");
            return View(model);
        }

        return RedirectToAction(nameof(Profile));
    }

    // ─────────────────────────────────────────────────────────────
    // LOGOUT
    // ─────────────────────────────────────────────────────────────
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Main", "Pages");
    }

    // ─────────────────────────────────────────────────────────────
    // PROFILE (GET)
    // ─────────────────────────────────────────────────────────────
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> Profile()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction(nameof(Login));

        var logins      = await _userManager.GetLoginsAsync(user);
        var hasGoogle   = logins.Any(l => l.LoginProvider == "Google");
        var token       = GenerateJwt(user);

        var vm = new ProfileViewModel
        {
            Id              = user.Id,
            Nick            = user.Nick,
            Email           = user.Email,
            PhoneNumber     = user.PhoneNumber,
            Avatar          = user.Avatar,
            Description     = user.Description,
            CreatedAt       = user.CreatedAt,
            HasGoogleLogin  = hasGoogle,
            GoogleConfigured = !string.IsNullOrEmpty(_config["Google:ClientId"]),
            JwtToken        = token
        };

        return View(vm);
    }

    // ─────────────────────────────────────────────────────────────
    // PROFILE (POST — update)
    // ─────────────────────────────────────────────────────────────
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(UpdateProfileViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ProfileError"] = "Проверьте правильность введённых данных.";
            return RedirectToAction(nameof(Profile));
        }

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction(nameof(Login));

        user.Nick        = model.Nick ?? user.Nick;
        user.Description = model.Description ?? user.Description;
        user.PhoneNumber = model.PhoneNumber ?? user.PhoneNumber;
        // Avatar is updated separately via UploadAvatar
        user.UpdatedAt   = DateTime.UtcNow;

        var result = await _userManager.UpdateAsync(user);
        TempData[result.Succeeded ? "ProfileSuccess" : "ProfileError"] =
            result.Succeeded ? "Профиль обновлён!" :
            string.Join("; ", result.Errors.Select(e => e.Description));

        return RedirectToAction(nameof(Profile));
    }

    // ─────────────────────────────────────────────────────────────
    // GOOGLE OAUTH — Link / External Login
    // ─────────────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> LinkGoogle(
        [FromServices] IAuthenticationSchemeProvider schemeProvider)
    {
        var scheme = await schemeProvider.GetSchemeAsync("Google");
        if (scheme == null)
        {
            TempData["ProfileError"] = "Google OAuth не настроен. Добавьте ClientId и ClientSecret в appsettings.json.";
            return RedirectToAction(nameof(Profile));
        }
        var redirectUrl = Url.Action(nameof(GoogleCallback), "AccountAuth");
        var props = _signInManager.ConfigureExternalAuthenticationProperties("Google", redirectUrl);
        return Challenge(props, "Google");
    }

    [HttpGet]
    public async Task<IActionResult> GoogleCallback()
    {
        var info = await _signInManager.GetExternalLoginInfoAsync();
        if (info == null)
        {
            TempData["ProfileError"] = "Не удалось получить данные от Google.";
            return RedirectToAction(nameof(Profile));
        }

        // If user is already logged in — link the external login
        if (User.Identity?.IsAuthenticated == true)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user != null)
            {
                var existing = await _userManager.FindByLoginAsync("Google", info.ProviderKey);
                if (existing != null && existing.Id != user.Id)
                {
                    TempData["ProfileError"] = "Этот Google аккаунт уже привязан к другому пользователю.";
                    return RedirectToAction(nameof(Profile));
                }

                var addResult = await _userManager.AddLoginAsync(user, info);
                TempData[addResult.Succeeded ? "ProfileSuccess" : "ProfileError"] =
                    addResult.Succeeded ? "Google аккаунт привязан!" :
                    string.Join("; ", addResult.Errors.Select(e => e.Description));
            }
            return RedirectToAction(nameof(Profile));
        }

        // If not logged in — try sign in via Google
        var signInResult = await _signInManager.ExternalLoginSignInAsync(
            info.LoginProvider, info.ProviderKey, isPersistent: false);

        if (signInResult.Succeeded)
            return RedirectToAction(nameof(Profile));

        // Register new user via Google
        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        var name  = info.Principal.FindFirstValue(ClaimTypes.Name);
        if (email == null) return RedirectToAction(nameof(Login));

        var newUser = new WebUser
        {
            UserName = email,
            Email    = email,
            Nick     = name,
            Avatar   = info.Principal.FindFirstValue("picture")
        };

        var createResult = await _userManager.CreateAsync(newUser);
        if (createResult.Succeeded)
        {
            await _userManager.AddLoginAsync(newUser, info);
            await _signInManager.SignInAsync(newUser, isPersistent: false);
            return RedirectToAction(nameof(Profile));
        }

        TempData["ProfileError"] = string.Join("; ", createResult.Errors.Select(e => e.Description));
        return RedirectToAction(nameof(Login));
    }

    // ─────────────────────────────────────────────────────────────
    // AVATAR UPLOAD
    // ─────────────────────────────────────────────────────────────
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadAvatar(IFormFile avatarFile,
        [FromServices] IWebHostEnvironment env)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction(nameof(Login));

        if (avatarFile == null || avatarFile.Length == 0)
        {
            TempData["ProfileError"] = "Файл не выбран.";
            return RedirectToAction(nameof(Profile));
        }

        // Validate size (max 5 MB)
        if (avatarFile.Length > 5 * 1024 * 1024)
        {
            TempData["ProfileError"] = "Файл слишком большой. Максимум 5 МБ.";
            return RedirectToAction(nameof(Profile));
        }

        // Validate extension
        var ext = Path.GetExtension(avatarFile.FileName).ToLowerInvariant();
        if (!new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" }.Contains(ext))
        {
            TempData["ProfileError"] = "Разрешены только изображения: jpg, png, gif, webp.";
            return RedirectToAction(nameof(Profile));
        }

        // Save to wwwroot/uploads/avatars/<userId><ext>
        var uploadsDir = Path.Combine(env.WebRootPath, "uploads", "avatars");
        Directory.CreateDirectory(uploadsDir);

        // Delete old avatar file if it was a local upload
        if (!string.IsNullOrEmpty(user.Avatar) && user.Avatar.StartsWith("/uploads/"))
        {
            var oldFile = Path.Combine(env.WebRootPath, user.Avatar.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(oldFile))
                System.IO.File.Delete(oldFile);
        }

        var fileName = $"{user.Id}{ext}";
        var filePath = Path.Combine(uploadsDir, fileName);
        await using var stream = new FileStream(filePath, FileMode.Create);
        await avatarFile.CopyToAsync(stream);

        user.Avatar    = $"/uploads/avatars/{fileName}";
        user.UpdatedAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        TempData["ProfileSuccess"] = "Аватар обновлён!";
        return RedirectToAction(nameof(Profile));
    }

    // ─────────────────────────────────────────────────────────────
    // UNLINK GOOGLE
    // ─────────────────────────────────────────────────────────────
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UnlinkGoogle()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return RedirectToAction(nameof(Login));

        var result = await _userManager.RemoveLoginAsync(user, "Google",
            (await _userManager.GetLoginsAsync(user))
            .FirstOrDefault(l => l.LoginProvider == "Google")?.ProviderKey ?? "");

        TempData[result.Succeeded ? "ProfileSuccess" : "ProfileError"] =
            result.Succeeded ? "Google аккаунт отвязан." :
            string.Join("; ", result.Errors.Select(e => e.Description));

        return RedirectToAction(nameof(Profile));
    }

    // ─────────────────────────────────────────────────────────────
    // JWT TOKEN API ENDPOINT
    // ─────────────────────────────────────────────────────────────
    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetToken()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();
        return Ok(new { token = GenerateJwt(user), expiresIn = 1440 * 60 });
    }

    // ─────────────────────────────────────────────────────────────
    // ACCENT COLOR — Save to account
    // ─────────────────────────────────────────────────────────────
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> SaveAccentColor([FromBody] SaveAccentRequest req)
    {
        if (string.IsNullOrWhiteSpace(req?.Color) ||
            !System.Text.RegularExpressions.Regex.IsMatch(req.Color, @"^#[0-9a-fA-F]{6}$"))
            return BadRequest("Invalid color");

        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Unauthorized();

        user.AccentColor = req.Color;
        user.UpdatedAt   = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);
        return Ok();
    }

    public record SaveAccentRequest(string? Color);

    // ─────────────────────────────────────────────────────────────
    // HELPER
    // ─────────────────────────────────────────────────────────────
    private string GenerateJwt(WebUser user)
    {
        var key     = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds   = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expires = DateTime.UtcNow.AddMinutes(
            double.Parse(_config["Jwt:ExpiresInMinutes"] ?? "1440"));

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub,   user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email ?? ""),
            new Claim(JwtRegisteredClaimNames.Jti,   Guid.NewGuid().ToString()),
            new Claim("nick",                         user.Nick ?? ""),
        };

        var token = new JwtSecurityToken(
            issuer:             _config["Jwt:Issuer"],
            audience:           _config["Jwt:Audience"],
            claims:             claims,
            expires:            expires,
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
