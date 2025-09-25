namespace ServiceScrapper.Controller;

public class BaseController<T> : IHostedService
{
    private readonly ILogger<BaseController<T>> _logger;
    private readonly IServiceProvider _services;
    private readonly IHttpClientFactory _httpClientFactory;

    private Task _executingTask;
    private readonly CancellationTokenSource _stoppingCts = new();

    public BaseController(ILogger<BaseController<T>> logger, IServiceProvider services, IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        _services = services;
        _httpClientFactory = httpClientFactory;
    }
    public Task StartAsync(CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
    public async Task ExecuteAsync(CancellationToken stoppingToken)  
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogInformation("Starting scrape cycle at {time}", DateTimeOffset.Now);

            try
            {
                await ScrapeAndSaveComponents(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in scrape cycle");
            }

            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);  // Цикл каждый час
        }

        _logger.LogInformation("Scrape service stopping");
    }

    private async Task ScrapeAndSaveComponents(CancellationToken stoppingToken)
    {
        
    }
    public Task StopAsync(CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }
}