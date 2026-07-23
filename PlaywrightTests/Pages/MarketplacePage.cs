namespace PlaywrightTests.Pages;

public class MarketplacePage
{
    private readonly IPage _page;

    public MarketplacePage(IPage page) => _page = page;

    public async Task GoToAsync() =>
        await _page.GotoAsync("http://localhost:5276/Marketplace/Index");

    public async Task GoToCreateAsync() =>
        await _page.GotoAsync("http://localhost:5276/Marketplace/Create");

    public async Task SearchAsync(string query)
    {
        await _page.FillAsync(".market-search-input", query);
        await _page.ClickAsync(".market-search-form [type='submit']");
    }

    public async Task CreateListingAsync(string title, string price)
    {
        await _page.FillAsync("[name='title']", title);
        await _page.FillAsync("[name='price']", price);
        await _page.ClickAsync(".btn-market--primary[type='submit']");
    }
}
