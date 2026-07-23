using PlaywrightTests.Pages;

namespace PlaywrightTests.Tests;

[TestFixture]
public class ForumTests : PageTest
{
    [Test]
    public async Task Forum_PageLoads_ShowsCategoriesOrEmpty()
    {
        var page = new ForumPage(Page);
        await page.GoToAsync();

        var cards = Page.Locator(".forum-cat-card");
        var empty = Page.Locator(".forum-empty");

        var hasCards = await cards.CountAsync() > 0;
        var isEmpty  = await empty.IsVisibleAsync();
        Assert.That(hasCards || isEmpty, Is.True);
    }

    [Test]
    public async Task Forum_PageLoads_HasTitle()
    {
        var page = new ForumPage(Page);
        await page.GoToAsync();

        await Expect(Page.Locator(".forum-hero__title")).ToBeVisibleAsync();
    }

    [Test]
    public async Task Forum_ClickCategory_NavigatesToCategory()
    {
        var page = new ForumPage(Page);
        await page.GoToAsync();

        var firstCard = Page.Locator(".forum-cat-card").First;
        var count = await Page.Locator(".forum-cat-card").CountAsync();

        if (count > 0)
        {
            await firstCard.ClickAsync();
            await Expect(Page).ToHaveURLAsync(new Regex(".*/Forum/Index/.*"));
        }
        else
        {
            Assert.Pass("Нет категорий для клика");
        }
    }
}
