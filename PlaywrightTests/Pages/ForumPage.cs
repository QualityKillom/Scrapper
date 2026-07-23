namespace PlaywrightTests.Pages;

public class ForumPage
{
    private readonly IPage _page;

    public ForumPage(IPage page) => _page = page;

    public async Task GoToAsync()
    {
        await _page.GotoAsync("http://localhost:5276/Forum/Index");
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }
}
