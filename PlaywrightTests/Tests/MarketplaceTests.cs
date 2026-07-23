using PlaywrightTests.Helpers;
using PlaywrightTests.Pages;

namespace PlaywrightTests.Tests;

[TestFixture]
public class MarketplaceTests : PageTest
{
    private const string TestEmail    = "твой@email.com";
    private const string TestPassword = "твойпароль";

    [Test]
    public async Task Marketplace_PageLoads_ShowsListingsOrEmpty()
    {
        var page = new MarketplacePage(Page);
        await page.GoToAsync();

        var grid  = Page.Locator(".market-grid");
        var empty = Page.Locator(".market-empty");

        // Либо карточки есть, либо блок "пусто" — в любом случае страница загрузилась
        var gridVisible  = await grid.IsVisibleAsync();
        var emptyVisible = await empty.IsVisibleAsync();
        Assert.That(gridVisible || emptyVisible, Is.True);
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
        await AuthHelper.LoginAsync(Page, TestEmail, TestPassword);

        var page = new MarketplacePage(Page);
        await page.GoToAsync();

        await Expect(Page.Locator("a[href*='Marketplace/Create']")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Marketplace_CreatePage_HasRequiredFields()
    {
        await AuthHelper.LoginAsync(Page, TestEmail, TestPassword);

        var page = new MarketplacePage(Page);
        await page.GoToCreateAsync();

        await Expect(Page.Locator("[name='title']")).ToBeVisibleAsync();
        await Expect(Page.Locator("[name='price']")).ToBeVisibleAsync();
    }
}
