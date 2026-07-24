using Microsoft.Playwright;

namespace PlaywrightTests.Pages;

public class LoginPage
{
    private readonly IPage _page;

    public LoginPage(IPage page) => _page = page;

    public async Task GoToAsync() =>
        await _page.GotoAsync("http://localhost:5276/AccountAuth/Login",
            new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });

    public async Task LoginAsync(string email, string password)
    {
        await _page.FillAsync("[name='Email']", email);
        await _page.FillAsync("[name='Password']", password);
        await _page.ClickAsync("[type='submit']");
    }
}