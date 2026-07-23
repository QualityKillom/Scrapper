using PlaywrightTests.Pages;

namespace PlaywrightTests.Tests;

[TestFixture]
public class AuthTests : PageTest
{
    [Test]
    public async Task Login_ValidCredentials_RedirectsToHome()
    {
        var page = new LoginPage(Page);
        await page.GoToAsync();
        await page.LoginAsync("твой@email.com", "твойпароль");

        await Expect(Page).ToHaveURLAsync(new Regex(".*/(?!Account/Login)"));
    }

    [Test]
    public async Task Login_WrongPassword_ShowsError()
    {
        var page = new LoginPage(Page);
        await page.GoToAsync();
        await page.LoginAsync("wrong@email.com", "wrongpassword");

        await Expect(Page.Locator(".auth-validation")).ToBeVisibleAsync();
    }
}