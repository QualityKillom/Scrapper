namespace Infrastructure_Scrapper.Services;

public interface IScraperService
{
    /// <summary>
    /// Фаза 1+2: берёт Link (категорийный URL), извлекает URLs товаров,
    /// затем скрапит каждый товар и сохраняет в Component.
    /// </summary>
    Task<ScraperResult> ScrapeAsync(Guid linkId, CancellationToken ct = default);

    /// <summary>
    /// Запускает скрапинг для всех активных Links.
    /// </summary>
    Task<ScraperResult> ScrapeAllActiveAsync(CancellationToken ct = default);
}

public record ScraperResult(int ProductUrlsFound, int ProductsScraped, int Skipped, List<string> Errors);
