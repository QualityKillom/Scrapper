using Microsoft.Playwright;

namespace PlaywrightTests.Pages;

public class RegisterPage
{
    private readonly IPage _page;

    public RegisterPage(IPage page) => _page = page;

    public async Task GoToAsync() =>
        await _page.GotoAsync("http://localhost:5276/AccountAuth/Register",
            new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });

    public async Task RegisterAsync(string name, string email, string password, string confirmPassword)
    {
        await _page.FillAsync("[name='Name']", name);
        await _page.FillAsync("[name='Email']", email);
        await _page.FillAsync("[name='Password']", password);
        await _page.FillAsync("[name='ConfirmPassword']", confirmPassword);
        await _page.ClickAsync("[type='submit']");
    }
}
