namespace Infrastructure_Scrapper.Services;

/// <summary>
/// Singleton that holds the current scraping CancellationTokenSource.
/// </summary>
public sealed class ScraperCancellation
{
    private CancellationTokenSource _cts = new();

    public CancellationToken Token => _cts.Token;

    public bool IsScraping { get; private set; }

    public void Start()
    {
        if (_cts.IsCancellationRequested)
            _cts = new CancellationTokenSource();
        IsScraping = true;
    }

    public void Stop()
    {
        _cts.Cancel();
        IsScraping = false;
    }

    public void Complete()
    {
        IsScraping = false;
    }
}
