using PlaywrightTests.Pages;

namespace PlaywrightTests.Tests;

[TestFixture]
public class ProductsTests : PageTest
{
    [Test]
    public async Task Products_PageLoads_ShowsProductsOrEmpty()
    {
        var page = new ProductsPage(Page);
        await page.GoToAsync();

        // На странице всегда есть либо сетка товаров, либо блок "пусто" —
        // ждём появления любого из них (ToBeVisibleAsync повторяет проверку до 5с)
        await Expect(Page.Locator(".products-grid, .market-empty")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Products_PageLoads_HasFilters()
    {
        var page = new ProductsPage(Page);
        await page.GoToAsync();

        await Expect(Page.Locator("[name='search']")).ToBeVisibleAsync();
        await Expect(Page.Locator("[name='categoryId']")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Products_Search_UpdatesUrl()
    {
        var page = new ProductsPage(Page);
        await page.GoToAsync();
        await page.SearchAsync("CPU");

        await Expect(Page).ToHaveURLAsync(new Regex(".*search=CPU.*"));
    }

    [Test]
    public async Task Products_ClickProduct_NavigatesToDetail()
    {
        var page = new ProductsPage(Page);
        await page.GoToAsync();

        var firstCard = Page.Locator(".product-card").First;
        var count = await Page.Locator(".product-card").CountAsync();

        if (count > 0)
        {
            await firstCard.ClickAsync();
            await Expect(Page).ToHaveURLAsync(new Regex(".*/Products/Detail/.*"));
        }
        else
        {
            Assert.Pass("Нет продуктов для клика");
        }
    }
}
