using PlaywrightTests.Pages;

namespace PlaywrightTests.Helpers;

public static class AuthHelper
{
    /// <summary>Пароль, которым регистрируются тестовые пользователи.</summary>
    public const string DefaultPassword = "Password123!";

    /// <summary>Логин существующего пользователя.</summary>
    public static async Task LoginAsync(IPage page, string email, string password)
    {
        var loginPage = new LoginPage(page);
        await loginPage.GoToAsync();
        await loginPage.LoginAsync(email, password);
        await page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);
    }

    /// <summary>
    /// Регистрирует нового уникального пользователя. В приложении после регистрации
    /// пользователь сразу авторизован — тесту не нужны заранее созданные креды.
    /// Возвращает email созданного пользователя.
    /// </summary>
    public static async Task<string> RegisterFreshUserAsync(IPage page)
    {
        var unique = Guid.NewGuid().ToString("N")[..8];
        var email  = $"test_{unique}@example.com";

        var register = new RegisterPage(page);
        await register.GoToAsync();
        await register.RegisterAsync($"Test {unique}", email, DefaultPassword, DefaultPassword);
        await page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        return email;
    }
}
