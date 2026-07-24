using PlaywrightTests.Helpers;
using PlaywrightTests.Pages;

namespace PlaywrightTests.Tests;

[TestFixture]
public class AuthTests : PageTest
{
    [Test]
    public async Task Register_NewUser_AuthenticatesAndRedirects()
    {
        // Регистрация нового пользователя. В приложении после регистрации
        // пользователь сразу авторизован и уходит со страницы регистрации.
        await AuthHelper.RegisterFreshUserAsync(Page);

        await Expect(Page).Not.ToHaveURLAsync(new Regex(".*/AccountAuth/Register"));
    }

    [Test]
    public async Task Login_WrongPassword_ShowsError()
    {
        var login = new LoginPage(Page);
        await login.GoToAsync();
        await login.LoginAsync("wrong@example.com", "wrongpassword");

        // Блок валидации становится видимым с текстом ошибки
        await Expect(Page.Locator(".auth-validation")).ToBeVisibleAsync();
    }
}
