using AngleSharp;
using AngleSharp.Dom;
using Domain.Entities.ForLink;
using Infrastructure_Scrapper.DAL;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;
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
    //  Phase 2: visit every ProductPage link, scrape specs → Component
    // ──────────────────────────────────────────────────────────────

    public async Task<ScraperResult> ScrapeSpecsAsync(CancellationToken ct = default)
    {
        var productLinkType = await _context.Set<LinkType>()
            .FirstOrDefaultAsync(lt => lt.Type == "ProductPage", ct);

        if (productLinkType is null)
            return new ScraperResult(0, 0, 0, ["ProductPage LinkType not found. Run category scrape first."]);

        var productLinks = await _context.Set<Link>()
            .Include(l => l.Category).ThenInclude(c => c!.Setting)
            .Include(l => l.Shop)
            .Where(l => l.LinkTypeId == productLinkType.Id && l.IsActive)
            .ToListAsync(ct);

        _logger.LogInformation("ScrapeSpecs: {Count} ProductPage links to process", productLinks.Count);

        int saved = 0, skipped = 0;
        var errors = new List<string>();

        foreach (var link in productLinks)
        {
            if (ct.IsCancellationRequested) break;
            if (string.IsNullOrWhiteSpace(link.Url)) { skipped++; continue; }

            try
            {
                var existing = await _context.Set<Component>()
                    .FirstOrDefaultAsync(c => c.Url == link.Url, ct);

                var html     = await FetchHtml(link.Url, ct);
                var document = await ParseHtml(html);

                var name     = ExtractProductName(document);
                var price    = ExtractPrice(document);
                var imageUrl = ExtractImageUrl(document, new Uri(link.Url));
                var specs    = ExtractSpecs(document);

                if (string.IsNullOrWhiteSpace(name))
                {
                    _logger.LogWarning("Could not extract product name from {Url}", link.Url);
                    skipped++;
                    continue;
                }

                if (existing is not null)
                {
                    existing.SetName(name);
                    existing.SetProductData(price, imageUrl, specs);
                    _logger.LogInformation("Updated component: {Name}", name);
                }
                else
                {
                    var component = new Component(
                        link.ShopId,
                        link.CategoryId,
                        productLinkType.Id,
                        name,
                        link.Url);
                    component.SetProductData(price, imageUrl, specs);
                    component.Activate();
                    _context.Set<Component>().Add(component);
                    _logger.LogInformation("Created component: {Name}", name);
                    saved++;
                }

                await _context.SaveChangesAsync(ct);
            }
            catch (Exception ex)
            {
                errors.Add($"[{link.Url}]: {ex.Message}");
                _logger.LogWarning(ex, "Failed to scrape specs from {Url}", link.Url);
            }

            // Polite delay to avoid hammering the server
            await Task.Delay(300, ct);
        }

        return new ScraperResult(productLinks.Count, saved, skipped, errors);
    }

    // ──────────────────────────────────────────────────────────────
    //  Filtered scraping (by shop / category / limit)
    // ──────────────────────────────────────────────────────────────

    public async Task<ScraperResult> ScrapeFilteredAsync(List<Guid> shopIds, List<Guid> categoryIds, CancellationToken ct = default)
    {
        var query = _context.Links
            .Include(l => l.Category).ThenInclude(c => c.Setting)
            .Include(l => l.Shop)
            .Include(l => l.LinkType)
            .Where(l => l.IsActive);

        var categoryPageType = await _context.Set<LinkType>()
            .FirstOrDefaultAsync(lt => lt.Type == "CategoryPage", ct);
        if (categoryPageType is not null)
            query = query.Where(l => l.LinkTypeId == categoryPageType.Id);

        if (shopIds.Count > 0)
            query = query.Where(l => shopIds.Contains(l.ShopId));

        if (categoryIds.Count > 0)
            query = query.Where(l => categoryIds.Contains(l.CategoryId));

        var links = await query.ToListAsync(ct);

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

    public async Task<ScraperResult> ScrapeSpecsFilteredAsync(List<Guid> shopIds, List<Guid> categoryIds, CancellationToken ct = default)
    {
        var productLinkType = await _context.Set<LinkType>()
            .FirstOrDefaultAsync(lt => lt.Type == "ProductPage", ct);

        if (productLinkType is null)
            return new ScraperResult(0, 0, 0, ["ProductPage LinkType not found. Run category scrape first."]);

        var query = _context.Set<Link>()
            .Include(l => l.Category).ThenInclude(c => c!.Setting)
            .Include(l => l.Shop)
            .Where(l => l.LinkTypeId == productLinkType.Id && l.IsActive);

        if (shopIds.Count > 0)
            query = query.Where(l => shopIds.Contains(l.ShopId));

        if (categoryIds.Count > 0)
            query = query.Where(l => categoryIds.Contains(l.CategoryId));

        var productLinks = await query.ToListAsync(ct);

        _logger.LogInformation("ScrapeSpecsFiltered: {Count} links (shops={Shops}, cats={Cats})",
            productLinks.Count, string.Join(",", shopIds), string.Join(",", categoryIds));

        int saved = 0, skipped = 0;
        var errors = new List<string>();

        foreach (var link in productLinks)
        {
            if (ct.IsCancellationRequested) break;
            if (string.IsNullOrWhiteSpace(link.Url)) { skipped++; continue; }

            try
            {
                var existing = await _context.Set<Component>()
                    .FirstOrDefaultAsync(c => c.Url == link.Url, ct);

                var html     = await FetchHtml(link.Url, ct);
                var document = await ParseHtml(html);

                var name     = ExtractProductName(document);
                var price    = ExtractPrice(document);
                var imageUrl = ExtractImageUrl(document, new Uri(link.Url));
                var specs    = ExtractSpecs(document);

                if (string.IsNullOrWhiteSpace(name)) { skipped++; continue; }

                if (existing is not null)
                {
                    existing.SetName(name);
                    existing.SetProductData(price, imageUrl, specs);
                }
                else
                {
                    var component = new Component(link.ShopId, link.CategoryId, productLinkType.Id, name, link.Url);
                    component.SetProductData(price, imageUrl, specs);
                    component.Activate();
                    _context.Set<Component>().Add(component);
                    saved++;
                }

                await _context.SaveChangesAsync(ct);
            }
            catch (Exception ex)
            {
                errors.Add($"[{link.Url}]: {ex.Message}");
                _logger.LogWarning(ex, "Failed to scrape specs from {Url}", link.Url);
            }

            await Task.Delay(300, ct);
        }

        return new ScraperResult(productLinks.Count, saved, skipped, errors);
    }

    // ──────────────────────────────────────────────────────────────
    //  Spec extraction helpers
    // ──────────────────────────────────────────────────────────────

    private static string ExtractProductName(IDocument doc)
    {
        // Try itemprop first, then common selectors, then first h1
        foreach (var sel in new[]
        {
            "[itemprop='name']", ".product-title", ".product-name",
            ".item-title", ".goods-title", "h1.title", "h1"
        })
        {
            var el = doc.QuerySelector(sel);
            var text = el?.TextContent?.Trim();
            if (!string.IsNullOrEmpty(text)) return text;
        }
        return "";
    }

    private static decimal? ExtractPrice(IDocument doc)
    {
        // Try meta[itemprop="price"], then visible price elements
        var metaPrice = doc.QuerySelector("meta[itemprop='price']")?.GetAttribute("content")
                     ?? doc.QuerySelector("[itemprop='price']")?.GetAttribute("content");
        if (!string.IsNullOrEmpty(metaPrice) && decimal.TryParse(
                metaPrice.Replace(",", "."), System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var mp))
            return mp;

        foreach (var sel in new[]
        {
            ".current-price", ".product-price", ".price-current",
            ".price__current", ".price", "[class*='price']"
        })
        {
            var el = doc.QuerySelector(sel);
            if (el is null) continue;
            var raw = Regex.Replace(el.TextContent, @"[^\d,\.]", "")
                           .Replace(",", ".");
            if (decimal.TryParse(raw, System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out var p) && p > 0)
                return p;
        }
        return null;
    }

    private static string? ExtractImageUrl(IDocument doc, Uri baseUri)
    {
        // og:image meta tag
        var og = doc.QuerySelector("meta[property='og:image']")?.GetAttribute("content");
        if (!string.IsNullOrEmpty(og)) return og;

        foreach (var sel in new[]
        {
            "[itemprop='image']", ".product-image img",
            ".gallery-main img", ".product-photo img",
            ".item-image img", "img.product-img"
        })
        {
            var img = doc.QuerySelector(sel);
            var src = img?.GetAttribute("src") ?? img?.GetAttribute("data-src");
            if (string.IsNullOrEmpty(src)) continue;
            return ToAbsolute(baseUri, src) ?? src;
        }
        return null;
    }

    /// <summary>
    /// Extracts specs from a product page.
    /// Tries three strategies in order:
    ///   1. &lt;table&gt; rows with 2 cells (key/value)
    ///   2. &lt;dl&gt; dt+dd pairs
    ///   3. Generic div-based key/value blocks
    /// Section headers (rows/cells spanning full width) are used as prefixes.
    /// </summary>
    private static Dictionary<string, string> ExtractSpecs(IDocument doc)
    {
        var specs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Strategy 1: table rows
        foreach (var table in doc.QuerySelectorAll("table"))
        {
            var section = "";
            foreach (var row in table.QuerySelectorAll("tr"))
            {
                var cells = row.QuerySelectorAll("td, th").ToList();
                if (cells.Count == 1)
                {
                    // Section header
                    var hdr = cells[0].TextContent.Trim();
                    if (!string.IsNullOrEmpty(hdr)) section = hdr;
                    continue;
                }
                if (cells.Count < 2) continue;

                var key = cells[0].TextContent.Trim().TrimEnd(':');
                var val = cells[1].TextContent.Trim();

                if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(val)) continue;

                // Build the final key: "Section > Key" if section is known
                var fullKey = string.IsNullOrEmpty(section) ? key : $"{section} > {key}";
                specs.TryAdd(fullKey, val);
            }

            if (specs.Count > 3) return specs; // Found a real specs table
        }

        if (specs.Count > 0) return specs;

        // Strategy 2: <dl>
        foreach (var dl in doc.QuerySelectorAll("dl"))
        {
            IElement? lastDt = null;
            foreach (var child in dl.Children)
            {
                if (child.TagName == "DT")
                {
                    lastDt = child;
                }
                else if (child.TagName == "DD" && lastDt is not null)
                {
                    var key = lastDt.TextContent.Trim().TrimEnd(':');
                    var val = child.TextContent.Trim();
                    if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(val))
                        specs.TryAdd(key, val);
                }
            }
        }

        if (specs.Count > 0) return specs;

        // Strategy 3: generic .spec-row / .characteristic divs
        foreach (var sel in new[] { ".spec-row", ".specification-row", ".characteristic", ".specs-item", ".property" })
        {
            foreach (var row in doc.QuerySelectorAll(sel))
            {
                var keyEl = row.QuerySelector(".spec-name, .name, .key, .label, dt, :first-child");
                var valEl = row.QuerySelector(".spec-value, .value, .val, dd, :last-child");
                if (keyEl is null || valEl is null || keyEl == valEl) continue;
                var key = keyEl.TextContent.Trim().TrimEnd(':');
                var val = valEl.TextContent.Trim();
                if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(val))
                    specs.TryAdd(key, val);
            }
            if (specs.Count > 0) return specs;
        }

        return specs;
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

        // ── Strategy 1: regex match (highest priority) ──────────────
        if (!string.IsNullOrWhiteSpace(pattern))
        {
            try
            {
                var rx = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.Compiled);
                var regexMatched = filtered.Where(u => rx.IsMatch(u)).ToList();
                _logger.LogDebug("Regex '{Pattern}' matched {Count}/{Total} links",
                    pattern, regexMatched.Count, filtered.Count);

                if (regexMatched.Count > 0)
                    return regexMatched;

                _logger.LogInformation(
                    "Regex found 0 results for {Url}, falling back to depth filter", link.Url);
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Invalid regex pattern '{Pattern}': {Error}", pattern, ex.Message);
            }
        }

        // ── Strategy 2: URL-depth filter (fallback) ──────────────
        // Product path must start with the category path and be deeper
        var categoryPath = baseUri.AbsolutePath.TrimEnd('/');
        var depthFiltered = filtered
            .Where(u =>
            {
                if (!Uri.TryCreate(u, UriKind.Absolute, out var uri)) return false;
                var path = uri.AbsolutePath.TrimEnd('/');
                return path.StartsWith(categoryPath, StringComparison.OrdinalIgnoreCase)
                       && path.Length > categoryPath.Length;
            })
            .ToList();

        if (depthFiltered.Count > 0)
            return depthFiltered;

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
            if (uri.Scheme != "http" && uri.Scheme != "https") continue;
            if (!string.Equals(uri.Host, baseUri.Host, StringComparison.OrdinalIgnoreCase)) continue;

            // Reject numeric-only or very short hosts (e.g. //123567 → https://123567)
            if (!uri.Host.Contains('.')) continue;

            // Strip query string and fragment for deduplication
            var clean = uri.GetLeftPart(UriPartial.Path).TrimEnd('/');

            // Must have at least one path segment beyond the root
            if (string.IsNullOrWhiteSpace(clean) || new Uri(clean).AbsolutePath == "/") continue;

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
