using AngleSharp;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;

namespace Web.Controllers;

[Route("api/currency")]
public class CurrencyController : Controller
{
    private const string CacheKey    = "agroprombank_rates";
    private const string BankUrl     = "https://www.agroprombank.com/eshche/poleznoe/kursy-valyut/";
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(30);

    private readonly IHttpClientFactory _httpFactory;
    private readonly IMemoryCache       _cache;
    private readonly ILogger<CurrencyController> _logger;

    public CurrencyController(
        IHttpClientFactory httpFactory,
        IMemoryCache cache,
        ILogger<CurrencyController> logger)
    {
        _httpFactory = httpFactory;
        _cache       = cache;
        _logger      = logger;
    }

    // GET /api/currency/rates
    [HttpGet("rates")]
    public async Task<IActionResult> GetRates()
    {
        if (_cache.TryGetValue(CacheKey, out var cached))
            return Json(cached);

        try
        {
            var client = _httpFactory.CreateClient();
            client.DefaultRequestHeaders.TryAddWithoutValidation(
                "User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");

            var html = await client.GetStringAsync(BankUrl);

            var config  = Configuration.Default;
            var context = BrowsingContext.New(config);
            var doc     = await context.OpenAsync(r => r.Content(html));

            var date = doc.QuerySelector("#cr-date")?.TextContent.Trim() ?? "";
            var rows = doc.QuerySelectorAll("#cr-table tbody tr");

            var rates = new List<object>();
            foreach (var row in rows)
            {
                var cells = row.QuerySelectorAll("td");
                if (cells.Length < 4) continue;

                var code = cells[0].QuerySelector("img")?.GetAttribute("alt")?.Trim() ?? "";
                if (string.IsNullOrEmpty(code)) continue;

                // cells[1] contains: "USD/RUP\n<p>Доллар США/Рубль ПМР</p>"
                var nameEl  = cells[1].QuerySelector("p");
                var name    = nameEl?.TextContent.Trim() ?? "";
                var pair    = cells[1].TextContent.Replace(name, "").Trim();

                var buy  = cells[2].TextContent.Trim();
                var sell = cells[3].TextContent.Trim();

                rates.Add(new { code, pair, name, buy, sell });
            }

            var result = new { date, rates, source = BankUrl };
            _cache.Set(CacheKey, result, CacheTtl);
            return Json(result);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch currency rates from {Url}", BankUrl);
            return Json(new { error = "Не удалось загрузить курсы валют", rates = Array.Empty<object>() });
        }
    }
}
