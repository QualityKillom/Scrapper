using PlaywrightTests.Pages;

namespace PlaywrightTests.Tests;

[TestFixture]
public class RegisterTests : PageTest
{
    [Test]
    public async Task Register_PasswordMismatch_ShowsError()
    {
        var page = new RegisterPage(Page);
        await page.GoToAsync();
        await page.RegisterAsync("TestUser", "mismatch@test.com", "Password123!", "WrongPassword!");

        // Ошибка несовпадения паролей показывается в валидации поля ConfirmPassword
        await Expect(Page.Locator("span[data-valmsg-for='ConfirmPassword']")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Register_EmptyFields_DoesNotSubmit()
    {
        var page = new RegisterPage(Page);
        await page.GoToAsync();
        await Page.ClickAsync("[type='submit']");

        // Остались на странице регистрации
        await Expect(Page).ToHaveURLAsync(new Regex(".*/AccountAuth/Register"));
    }

    [Test]
    public async Task Register_PageLoads_HasForm()
    {
        var page = new RegisterPage(Page);
        await page.GoToAsync();

        await Expect(Page.Locator("[name='Email']")).ToBeVisibleAsync();
        await Expect(Page.Locator("[name='Password']")).ToBeVisibleAsync();
        await Expect(Page.Locator("[name='ConfirmPassword']")).ToBeVisibleAsync();
    }
}
