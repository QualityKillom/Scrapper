using PlaywrightTests.Pages;

namespace PlaywrightTests.Helpers;

public static class AuthHelper
{
    public static async Task LoginAsync(IPage page, string email, string password)
    {
        var loginPage = new LoginPage(page);
        await loginPage.GoToAsync();
        await loginPage.LoginAsync(email, password);
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }
}
