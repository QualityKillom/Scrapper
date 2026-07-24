namespace PlaywrightTests.Pages;

public class ProductsPage
{
    private readonly IPage _page;

    public ProductsPage(IPage page) => _page = page;

    public async Task GoToAsync() =>
        await _page.GotoAsync("http://localhost:5276/Products/Index",
            new PageGotoOptions { WaitUntil = WaitUntilState.DOMContentLoaded });

    public async Task SearchAsync(string query)
    {
        await _page.FillAsync("[name='search']", query);
        await _page.ClickAsync(".btn-market--primary[type='submit']");
    }
}
