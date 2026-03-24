namespace Infrastructure_Scrapper.Services;

/// <summary>
/// Singleton that holds the current scraping CancellationTokenSource.
/// </summary>
public sealed class ScraperCancellation
{
    private CancellationTokenSource _cts = new();

    public CancellationToken Token => _cts.Token;

    public bool IsScraping { get; private set; }

    public string? LastResult { get; private set; }

    public void Start()
    {
        if (_cts.IsCancellationRequested)
            _cts = new CancellationTokenSource();
        IsScraping = true;
        LastResult = null;
    }

    public void Stop()
    {
        _cts.Cancel();
        IsScraping = false;
        LastResult = "Парсинг остановлен вручную.";
    }

    public void Complete(string result)
    {
        IsScraping = false;
        LastResult = result;
    }
}
