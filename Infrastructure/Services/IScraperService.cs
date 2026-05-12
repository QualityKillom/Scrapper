namespace Infrastructure_Scrapper.Services;

public interface IScraperService
{
    /// <summary>
    /// Фаза 1: берёт CategoryPage Link, извлекает URLs товаров, сохраняет как ProductPage Links.
    /// </summary>
    Task<ScraperResult> ScrapeAsync(Guid linkId, CancellationToken ct = default);

    /// <summary>
    /// Запускает фазу 1 для всех активных CategoryPage Links.
    /// </summary>
    Task<ScraperResult> ScrapeAllActiveAsync(CancellationToken ct = default);

    /// <summary>
    /// Фаза 2: обходит все ProductPage Links, скрапит название/цену/картинку/характеристики,
    /// сохраняет/обновляет записи в таблице Component.
    /// </summary>
    Task<ScraperResult> ScrapeSpecsAsync(CancellationToken ct = default);

    /// <summary>
    /// Фаза 1 с фильтрами: скрапит CategoryPage ссылки по выбранным магазинам и/или категориям.
    /// </summary>
    Task<ScraperResult> ScrapeFilteredAsync(List<Guid> shopIds, List<Guid> categoryIds, CancellationToken ct = default);

    /// <summary>
    /// Фаза 2 с фильтрами: скрапит характеристики по выбранным магазинам и/или категориям.
    /// </summary>
    Task<ScraperResult> ScrapeSpecsFilteredAsync(List<Guid> shopIds, List<Guid> categoryIds, CancellationToken ct = default);
}

public record ScraperResult(int ProductUrlsFound, int ProductsScraped, int Skipped, List<string> Errors);
