using Domain.LinkEntities;
using Infrastructure.DAL;

namespace ServiceScrapper.Controller;

public class GpuController : BaseController<GPULink>
{
    public GpuController(IServiceScopeFactory scopeFactory, ILogger<BaseController<GPULink>> logger, IHtmlScraper scraper)
        : base(scopeFactory, logger, scraper)
    {
    }

    protected override async Task ProcessScrapedDataAsync(GPULink link, ScrapedData scrapedData, ServiceDbContext dbContext)
    {
        _logger.LogInformation($"Processing GPU data from {link.Url}: {scrapedData.Content}");
        // Логика обработки данных для GPU (например, парсинг модели, цены и т.д.)
        // Пример: сохранение данных в другую таблицу
        // var gpuDetails = new GpuDetails { LinkId = link.Id, Model = parsedModel, Price = parsedPrice };
        // dbContext.GpuDetails.Add(gpuDetails);

        await Task.CompletedTask;
    }
}