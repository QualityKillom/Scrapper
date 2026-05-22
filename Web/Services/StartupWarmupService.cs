using Microsoft.Extensions.Caching.Hybrid;
using Web.Controllers; // ComponentTabDto, ProductsController

namespace Web.Services;

/// <summary>
/// Запускается при старте приложения и прогревает кэш данными из БД,
/// чтобы первые запросы к сборщику и каталогу открывались без задержки.
/// </summary>
public class StartupWarmupService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<StartupWarmupService> _logger;

    private static readonly string[] BuilderTabs =
        ["cpu", "gpu", "ram", "motherboard", "storage", "psu", "cooling", "case"];

    public StartupWarmupService(
        IServiceScopeFactory scopeFactory,
        ILogger<StartupWarmupService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger       = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Small delay so migrations/seed finish first
        await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);

        _logger.LogInformation("[Warmup] Pre-warming builder tab cache…");

        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var cache      = scope.ServiceProvider.GetRequiredService<HybridCache>();
            var controller = scope.ServiceProvider.GetRequiredService<ProductsController>();

            foreach (var tab in BuilderTabs)
            {
                if (stoppingToken.IsCancellationRequested) break;
                try
                {
                    await cache.GetOrCreateAsync<ComponentTabDto[]>(
                        $"by_category:{tab}",
                        async ct => await controller.FetchByCategory(tab, ct),
                        new HybridCacheEntryOptions { Expiration = TimeSpan.FromMinutes(10) },
                        cancellationToken: stoppingToken);

                    _logger.LogInformation("[Warmup] tab '{Tab}' cached", tab);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "[Warmup] Failed to warm tab '{Tab}'", tab);
                }
            }

            _logger.LogInformation("[Warmup] Done.");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[Warmup] Warmup failed");
        }
    }
}
