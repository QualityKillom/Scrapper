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

    // Segments in URL path that indicate it is NOT a product page
    private static readonly string[] SkipSegments =
    [
        "/page/", "/stranica/", "/p/",
        "?page=", "&page=", "?sort", "&sort", "?order", "&order",
        "?filter", "&filter", "?view=", "&view=",
        "/tag/", "/tags/", "/brand/", "/filter/", "/search",
        "#", "javascript:", "mailto:", "tel:"
    ];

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

        int totalUrls = 0, totalSaved = 0, totalSkipped = 0;
        var allErrors = new List<string>();

        foreach (var link in links)
        {
            if (ct.IsCancellationRequested) break;
            var result = await ScrapeLink(link, ct);
            totalUrls    += result.ProductUrlsFound;
            totalSaved   += result.ProductsScraped;
            totalSkipped += result.Skipped;
            allErrors.AddRange(result.Errors);
        }

        return new ScraperResult(totalUrls, totalSaved, totalSkipped, allErrors);
    }

    // ──────────────────────────────────────────────────────────────
    //  Scrape one source link → collect product URLs → save as Links
    // ──────────────────────────────────────────────────────────────

    private async Task<ScraperResult> ScrapeLink(Link sourceLink, CancellationToken ct)
    {
        var errors = new List<string>();
        List<string> productUrls;

        // Resolve "ProductPage" link type — create it if missing
        var productLinkType = await _context.Set<LinkType>()
            .FirstOrDefaultAsync(lt => lt.Type == "ProductPage", ct);

        if (productLinkType is null)
        {
            productLinkType = new LinkType("ProductPage");
            productLinkType.Activate();
            _context.Set<LinkType>().Add(productLinkType);
            await _context.SaveChangesAsync(ct);
        }

        try
        {
            productUrls = await CollectProductUrls(sourceLink, ct);
            _logger.LogInformation("Link {Url}: found {Count} product URLs",
                sourceLink.Url, productUrls.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to collect URLs from {Url}", sourceLink.Url);
            return new ScraperResult(0, 0, 0, [$"[{sourceLink.Url}]: {ex.Message}"]);
        }

        int saved = 0, skipped = 0;

        foreach (var url in productUrls)
        {
            if (ct.IsCancellationRequested) break;

            try
            {
                bool exists = await _context.Set<Link>()
                    .AnyAsync(l => l.Url == url, ct);

                if (exists) { skipped++; continue; }

                var newLink = new Link(
                    sourceLink.ShopId,
                    sourceLink.CategoryId,
                    productLinkType.Id,
                    url);

                newLink.Activate();
                _context.Set<Link>().Add(newLink);
                await _context.SaveChangesAsync(ct);
                saved++;

                _logger.LogInformation("Saved link: {Url}", url);
            }
            catch (Exception ex)
            {
                errors.Add($"[{url}]: {ex.Message}");
                _logger.LogWarning(ex, "Failed to save link {Url}", url);
            }

            await Task.Delay(200, ct);
        }

        return new ScraperResult(productUrls.Count, saved, skipped, errors);
    }

    // ──────────────────────────────────────────────────────────────
    //  Collect product URLs from a category page
    //
    //  Strategy:
    //  1. Extract all <a href> from the page
    //  2. Keep only same-host links
    //  3. Apply URL-depth filter (link must be deeper than category URL)
    //  4. Apply regex pattern from Setting if provided
    //  5. If URL-depth yields nothing, fall back to regex-only filter
    // ──────────────────────────────────────────────────────────────

    private async Task<List<string>> CollectProductUrls(Link link, CancellationToken ct)
    {
        var html     = await FetchHtml(link.Url, ct);
        var document = await ParseHtml(html);
        var baseUri  = new Uri(link.Url);
        var pattern  = link.Category?.Setting?.Pattern;

        // Extract all same-domain links
        var allSameDomain = ExtractSameDomainLinks(document, baseUri);

        // Remove obvious non-product URLs
        var filtered = allSameDomain
            .Where(u => !SkipSegments.Any(s =>
                u.Contains(s, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        // Apply regex pattern if provided
        List<string> regexMatched = filtered;
        if (!string.IsNullOrWhiteSpace(pattern))
        {
            try
            {
                var rx = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.Compiled);
                regexMatched = filtered.Where(u => rx.IsMatch(u)).ToList();
                _logger.LogDebug("Regex '{Pattern}' matched {Count}/{Total} links",
                    pattern, regexMatched.Count, filtered.Count);
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Invalid regex pattern '{Pattern}': {Error}", pattern, ex.Message);
                // Fall through — use URL-depth filter instead
            }
        }

        // URL-depth filter: link path must be strictly longer than category path
        var categoryPath = baseUri.AbsolutePath.TrimEnd('/');
        var depthFiltered = regexMatched
            .Where(u =>
            {
                if (!Uri.TryCreate(u, UriKind.Absolute, out var uri)) return false;
                var path = uri.AbsolutePath.TrimEnd('/');
                return path.StartsWith(categoryPath, StringComparison.OrdinalIgnoreCase)
                       && path.Length > categoryPath.Length;
            })
            .ToList();

        // If depth filter found results — use them (most accurate)
        if (depthFiltered.Count > 0)
            return depthFiltered;

        // Fallback: use regex-matched results regardless of depth
        // (handles shops where product URLs don't share the category prefix)
        if (!string.IsNullOrWhiteSpace(pattern) && regexMatched.Count > 0)
        {
            _logger.LogInformation(
                "URL-depth filter found 0 results for {Url}, falling back to regex-only ({Count} links)",
                link.Url, regexMatched.Count);
            return regexMatched;
        }

        _logger.LogWarning("No product URLs found for {Url}. Category path: {Path}", link.Url, categoryPath);
        return [];
    }

    private static List<string> ExtractSameDomainLinks(IDocument document, Uri baseUri)
    {
        var urls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var el in document.QuerySelectorAll("a[href]"))
        {
            var href = el.GetAttribute("href");
            if (string.IsNullOrWhiteSpace(href)) continue;

            var absolute = ToAbsolute(baseUri, href);
            if (absolute is null) continue;

            if (!Uri.TryCreate(absolute, UriKind.Absolute, out var uri)) continue;
            if (!string.Equals(uri.Host, baseUri.Host, StringComparison.OrdinalIgnoreCase)) continue;

            // Strip query string and fragment for deduplication
            var clean = uri.GetLeftPart(UriPartial.Path).TrimEnd('/');
            if (!string.IsNullOrWhiteSpace(clean))
                urls.Add(clean);
        }

        return [.. urls];
    }

    // ──────────────────────────────────────────────────────────────
    //  Helpers
    // ──────────────────────────────────────────────────────────────

    private async Task<string> FetchHtml(string url, CancellationToken ct)
    {
        var client = _httpFactory.CreateClient("Scraper");
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("User-Agent", UserAgent);
        request.Headers.Add("Accept-Language", "ru-RU,ru;q=0.9,ro;q=0.8,en;q=0.7");
        var response = await client.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(ct);
    }

    private static async Task<IDocument> ParseHtml(string html)
    {
        var config  = Configuration.Default;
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
}
