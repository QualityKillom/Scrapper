using Domain.ValueObject;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Threading;
using System.Threading.Tasks;
using Domain.LinkEntities;
using Infrastructure.DAL;
using Microsoft.EntityFrameworkCore;

namespace ServiceScrapper.Controller;

public abstract class BaseController<T> : IHostedService where T : Link, new()
{
    private readonly IServiceScopeFactory _scopeFactory;
    protected readonly ILogger<BaseController<T>> _logger;
    private readonly IHtmlScraper _scraper;
    private Timer _timer;

    protected BaseController(IServiceScopeFactory scopeFactory, ILogger<BaseController<T>> logger, IHtmlScraper scraper)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _scraper = scraper;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation($"Starting {typeof(T).Name} Controller...");
        _timer = new Timer(ExecuteAsync, null, TimeSpan.Zero, TimeSpan.FromMinutes(60)); // Запуск каждые 60 минут
        return Task.CompletedTask;
    }

    private async void ExecuteAsync(object state)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ServiceDbContext>();

        try
        {
            // Получение активных ссылок из базы данных
            var links = await dbContext.Set<T>()
                .Where(l => l.IsActive)
                .ToListAsync();

            foreach (var link in links)
            {
                try
                {
                    // Скрейпинг данных
                    var scrapedData = await _scraper.ScrapeAsync(link.Url);
                    await ProcessScrapedDataAsync(link, scrapedData, dbContext);

                    // Обновление времени изменения
                    link.UpdatedAt = DateTime.UtcNow;
                    dbContext.Update(link);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error processing link {link.Url} for {typeof(T).Name}");
                }
            }

            await dbContext.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error in {typeof(T).Name} Controller execution");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation($"Stopping {typeof(T).Name} Controller...");
        _timer?.Change(Timeout.Infinite, 0);
        return Task.CompletedTask;
    }

    protected abstract Task ProcessScrapedDataAsync(T link, ScrapedData scrapedData, ServiceDbContext dbContext);
}

// Интерфейс для HTML-скрейпера
public interface IHtmlScraper
{
    Task<ScrapedData> ScrapeAsync(string url);
}

// Класс для хранения данных, полученных от скрейпера
public class ScrapedData
{
    public string Content { get; set; }
}
