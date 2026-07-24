using PlaywrightTests.Helpers;
using PlaywrightTests.Pages;

namespace PlaywrightTests.Tests;

[TestFixture]
public class MarketplaceTests : PageTest
{
    [Test]
    public async Task Marketplace_PageLoads_ShowsListingsOrEmpty()
    {
        var page = new MarketplacePage(Page);
        await page.GoToAsync();

        // Либо карточки, либо блок "пусто" — ждём появления любого (retry до 5с)
        await Expect(Page.Locator(".market-grid, .market-empty")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Marketplace_UnauthenticatedUser_SeesLoginButton()
    {
        var page = new MarketplacePage(Page);
        await page.GoToAsync();

        await Expect(Page.Locator("text=Войти чтобы продать ПК")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Marketplace_Search_UpdatesUrl()
    {
        var page = new MarketplacePage(Page);
        await page.GoToAsync();
        await page.SearchAsync("RTX");

        await Expect(Page).ToHaveURLAsync(new Regex(".*search=RTX.*"));
    }

    [Test]
    public async Task Marketplace_AuthenticatedUser_SeesCreateButton()
    {
        await AuthHelper.RegisterFreshUserAsync(Page);

        var page = new MarketplacePage(Page);
        await page.GoToAsync();

        await Expect(Page.Locator("a[href*='Marketplace/Create']")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Marketplace_CreatePage_HasRequiredFields()
    {
        await AuthHelper.RegisterFreshUserAsync(Page);

        var page = new MarketplacePage(Page);
        await page.GoToCreateAsync();

        await Expect(Page.Locator("[name='title']")).ToBeVisibleAsync();
        await Expect(Page.Locator("[name='price']")).ToBeVisibleAsync();
    }
}
