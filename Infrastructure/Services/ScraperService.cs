using AngleSharp;
using AngleSharp.Dom;
using Domain.Entities.ForLink;
using Infrastructure_Scrapper.DAL;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;

namespace Infrastructure_Scrapper.Services;

public class ScraperService : IScraperService
{
    private readonly ServiceDbContext _context;
    private readonly IHttpClientFactory _httpFactory;
    private readonly ILogger<ScraperService> _logger;

    private static readonly string UserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
        "(KHTML, like Gecko) Chrome/124.0.0.0 Safari/537.36";

    public ScraperService(
        ServiceDbContext context,
        IHttpClientFactory httpFactory,
        ILogger<ScraperService> logger)
    {
        _context = context;
        _httpFactory = httpFactory;
        _logger = logger;
    }

    // ──────────────────────────────────────────────────────────────
    //  Public API
    // ──────────────────────────────────────────────────────────────

    public async Task<ScraperResult> ScrapeAsync(Guid linkId, CancellationToken ct = default)
    {
        var link = await _context.Links
            .Include(l => l.Category).ThenInclude(c => c.Setting)
            .Include(l => l.Shop)
            .Include(l => l.LinkType)
            .FirstOrDefaultAsync(l => l.Id == linkId, ct);

        if (link is null)
            return new ScraperResult(0, 0, 0, ["Link not found"]);

        return await ScrapeLink(link, ct);
    }

    public async Task<ScraperResult> ScrapeAllActiveAsync(CancellationToken ct = default)
    {
        var links = await _context.Links
            .Include(l => l.Category).ThenInclude(c => c.Setting)
            .Include(l => l.Shop)
            .Include(l => l.LinkType)
            .Where(l => l.IsActive)
            .ToListAsync(ct);

        int totalUrls = 0, totalScraped = 0, totalSkipped = 0;
        var allErrors = new List<string>();

        foreach (var link in links)
        {
            if (ct.IsCancellationRequested) break;
            var result = await ScrapeLink(link, ct);
            totalUrls += result.ProductUrlsFound;
            totalScraped += result.ProductsScraped;
            totalSkipped += result.Skipped;
            allErrors.AddRange(result.Errors);
        }

        return new ScraperResult(totalUrls, totalScraped, totalSkipped, allErrors);
    }

    // ──────────────────────────────────────────────────────────────
    //  Phase 1: category page → product URLs
    // ──────────────────────────────────────────────────────────────

    private async Task<ScraperResult> ScrapeLink(Link link, CancellationToken ct)
    {
        var errors = new List<string>();
        List<string> productUrls;

        try
        {
            productUrls = await Phase1_GetProductUrls(link, ct);
            _logger.LogInformation("Link {Url}: found {Count} product URLs", link.Url, productUrls.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Phase 1 failed for {Url}", link.Url);
            return new ScraperResult(0, 0, 0, [$"Phase 1 [{link.Url}]: {ex.Message}"]);
        }

        int scraped = 0, skipped = 0;

        foreach (var productUrl in productUrls)
        {
            if (ct.IsCancellationRequested) break;

            // Skip already scraped
            bool exists = await _context.Set<Component>()
                .AnyAsync(c => c.Url == productUrl, ct);

            if (exists) { skipped++; continue; }

            try
            {
                var data = await Phase2_ScrapeProduct(productUrl, ct);
                await SaveComponent(data, link, ct);
                scraped++;
                _logger.LogInformation("Scraped: {Name} @ {Url}", data.Name, productUrl);
            }
            catch (Exception ex)
            {
                errors.Add($"Product [{productUrl}]: {ex.Message}");
                _logger.LogWarning(ex, "Failed to scrape product {Url}", productUrl);
            }

            // Throttle — be polite to servers
            await Task.Delay(600, ct);
        }

        return new ScraperResult(productUrls.Count, scraped, skipped, errors);
    }

    private async Task<List<string>> Phase1_GetProductUrls(Link link, CancellationToken ct)
    {
        var html = await FetchHtml(link.Url, ct);
        var document = await ParseHtml(html);
        var baseUri = new Uri(link.Url);
        var pattern = link.Category.Setting.Pattern;

        // The pattern can be either:
        //  - a CSS selector that matches <a> elements directly
        //  - a CSS selector that matches containers containing <a>
        var elements = document.QuerySelectorAll(pattern);
        var urls = new HashSet<string>();

        foreach (var el in elements)
        {
            var href = el.TagName == "A"
                ? el.GetAttribute("href")
                : el.QuerySelector("a")?.GetAttribute("href");

            if (string.IsNullOrWhiteSpace(href)) continue;
            var absolute = ToAbsolute(baseUri, href);
            if (absolute is not null) urls.Add(absolute);
        }

        return urls.ToList();
    }

    // ──────────────────────────────────────────────────────────────
    //  Phase 2: product page → name, price, image, specs
    // ──────────────────────────────────────────────────────────────

    private async Task<ScrapedProductData> Phase2_ScrapeProduct(string url, CancellationToken ct)
    {
        var html = await FetchHtml(url, ct);
        var document = await ParseHtml(html);
        var baseUri = new Uri(url);

        var name = ExtractName(document) ?? "Unknown";
        var price = ExtractPrice(document);
        var imageUrl = ExtractImage(document, baseUri);
        var specs = ExtractSpecs(document);

        return new ScrapedProductData(name, url, price, imageUrl, specs);
    }

    // ──────────────────────────────────────────────────────────────
    //  Extractors
    // ──────────────────────────────────────────────────────────────

    private static string? ExtractName(IDocument doc)
    {
        var candidates = new[]
        {
            "h1[itemprop='name']", "h1.product-title", "h1.product_title",
            "h1.product-name", ".product__title h1", ".product-page__title",
            ".product-card__title", "h1.title", "h1"
        };
        foreach (var sel in candidates)
        {
            var text = doc.QuerySelector(sel)?.TextContent?.Trim();
            if (!string.IsNullOrWhiteSpace(text)) return text;
        }
        return null;
    }

    private static decimal? ExtractPrice(IDocument doc)
    {
        var candidates = new[]
        {
            "[itemprop='price']", ".product-price__current", ".price-current",
            ".offer-price", ".product__price .price", ".price-box .price",
            ".current-price", ".price-new", "span.price", ".product-price",
            ".price"
        };

        foreach (var sel in candidates)
        {
            var el = doc.QuerySelector(sel);
            if (el is null) continue;

            var raw = el.GetAttribute("content") ?? el.TextContent;
            if (string.IsNullOrWhiteSpace(raw)) continue;

            // Remove everything except digits, dots, commas
            var digits = Regex.Replace(raw, @"[^\d,\.]", "")
                               .TrimEnd('.').TrimEnd(',');
            // Normalise decimal separator — take only the last one
            var lastDot = digits.LastIndexOf('.');
            var lastComma = digits.LastIndexOf(',');
            if (lastComma > lastDot)
                digits = digits.Replace(".", "").Replace(",", ".");
            else
                digits = digits.Replace(",", "");

            if (decimal.TryParse(digits,
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out var price) && price > 0)
                return price;
        }

        return null;
    }

    private static string? ExtractImage(IDocument doc, Uri baseUri)
    {
        var candidates = new[]
        {
            "[itemprop='image']", ".product-image img", ".product__image img",
            ".product-gallery img", ".gallery-main img",
            ".product-card__image img", "img.product-img"
        };

        foreach (var sel in candidates)
        {
            var el = doc.QuerySelector(sel);
            if (el is null) continue;

            var src = el.GetAttribute("src")
                     ?? el.GetAttribute("data-src")
                     ?? el.GetAttribute("data-lazy-src")
                     ?? el.GetAttribute("content");

            if (!string.IsNullOrWhiteSpace(src))
                return ToAbsolute(baseUri, src);
        }
        return null;
    }

    private static Dictionary<string, string> ExtractSpecs(IDocument doc)
    {
        var specs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Pattern 1: <table> rows with 2 cells
        var tableSelectors = new[]
        {
            ".product-attributes table tr",
            ".characteristics table tr",
            ".specs-table tr",
            ".product-specs tr",
            "table.properties tr",
            "table tr"
        };
        foreach (var sel in tableSelectors)
        {
            foreach (var row in doc.QuerySelectorAll(sel))
            {
                var cells = row.QuerySelectorAll("td, th").ToList();
                if (cells.Count < 2) continue;
                var key = cells[0].TextContent.Trim().TrimEnd(':');
                var val = cells[1].TextContent.Trim();
                if (!string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(val))
                    specs.TryAdd(key, val);
            }
            if (specs.Count > 3) break;
        }

        // Pattern 2: <dl> definition lists
        if (specs.Count < 3)
        {
            foreach (var dt in doc.QuerySelectorAll("dl dt"))
            {
                var dd = dt.NextElementSibling;
                if (dd?.TagName != "DD") continue;
                var key = dt.TextContent.Trim().TrimEnd(':');
                var val = dd.TextContent.Trim();
                if (!string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(val))
                    specs.TryAdd(key, val);
            }
        }

        // Pattern 3: <li> items with colon
        if (specs.Count < 3)
        {
            var liSelectors = new[]
            {
                ".product-attributes li", ".specifications li",
                ".product-params li", ".product-properties li",
                ".props_list li", ".characteristics li"
            };
            foreach (var sel in liSelectors)
            {
                foreach (var li in doc.QuerySelectorAll(sel))
                {
                    var text = li.TextContent.Trim();
                    var idx = text.IndexOf(':');
                    if (idx <= 0 || idx >= text.Length - 1) continue;
                    var key = text[..idx].Trim();
                    var val = text[(idx + 1)..].Trim();
                    if (!string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(val))
                        specs.TryAdd(key, val);
                }
                if (specs.Count > 3) break;
            }
        }

        // Pattern 4: paired divs/spans with class "label"/"value"
        if (specs.Count < 3)
        {
            var labelSelectors = new[]
            {
                ".prop-name", ".attribute-label", ".spec-label", ".param-name"
            };
            foreach (var sel in labelSelectors)
            {
                foreach (var labelEl in doc.QuerySelectorAll(sel))
                {
                    var valueEl = labelEl.NextElementSibling;
                    if (valueEl is null) continue;
                    var key = labelEl.TextContent.Trim().TrimEnd(':');
                    var val = valueEl.TextContent.Trim();
                    if (!string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(val))
                        specs.TryAdd(key, val);
                }
                if (specs.Count > 3) break;
            }
        }

        return specs;
    }

    // ──────────────────────────────────────────────────────────────
    //  Persistence
    // ──────────────────────────────────────────────────────────────

    private async Task SaveComponent(ScrapedProductData data, Link link, CancellationToken ct)
    {
        var existing = await _context.Set<Component>()
            .FirstOrDefaultAsync(c => c.Url == data.Url, ct);

        if (existing is not null)
        {
            existing.SetProductData(data.Price, data.ImageUrl, data.Specs);
        }
        else
        {
            var component = new Component(
                link.ShopId,
                link.CategoryId,
                link.LinkTypeId,
                data.Name,
                data.Url);

            component.SetProductData(data.Price, data.ImageUrl, data.Specs);
            _context.Set<Component>().Add(component);
        }

        await _context.SaveChangesAsync(ct);
    }

    // ──────────────────────────────────────────────────────────────
    //  Helpers
    // ──────────────────────────────────────────────────────────────

    private async Task<string> FetchHtml(string url, CancellationToken ct)
    {
        var client = _httpFactory.CreateClient("Scraper");
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("User-Agent", UserAgent);
        request.Headers.Add("Accept-Language", "ru-RU,ru;q=0.9,en;q=0.8");
        var response = await client.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(ct);
    }

    private static async Task<IDocument> ParseHtml(string html)
    {
        var config = Configuration.Default;
        var context = BrowsingContext.New(config);
        return await context.OpenAsync(r => r.Content(html));
    }

    private static string? ToAbsolute(Uri baseUri, string href)
    {
        if (href.StartsWith("//"))
            href = baseUri.Scheme + ":" + href;

        if (Uri.TryCreate(href, UriKind.Absolute, out var abs))
            return abs.ToString();

        if (Uri.TryCreate(baseUri, href, out var rel))
            return rel.ToString();

        return null;
    }

    private sealed record ScrapedProductData(
        string Name,
        string Url,
        decimal? Price,
        string? ImageUrl,
        Dictionary<string, string> Specs);
}
