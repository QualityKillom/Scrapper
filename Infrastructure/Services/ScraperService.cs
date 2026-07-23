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
        // Фаза 1 обрабатывает только источники типа ProductPage (общие/категорийные страницы),
        // чтобы не пытаться собирать товары с уже извлечённых товарных ссылок.
        var sourceType = await _context.Set<LinkType>()
            .FirstOrDefaultAsync(lt => lt.Type == "ProductPage", ct);

        var links = await _context.Links
            .Include(l => l.Category).ThenInclude(c => c.Setting)
            .Include(l => l.Shop)
            .Include(l => l.LinkType)
            .Where(l => l.IsActive && (sourceType == null || l.LinkTypeId == sourceType.Id))
            .ToListAsync(ct);

        _logger.LogInformation("ScrapeAllActive: {Count} ProductPage-источников к обработке", links.Count);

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

        // Фаза 1: источник — ссылки типа ProductPage (общие/категорийные страницы),
        // найденные товарные URL сохраняются как CategoryPage.
        var resultLinkType = await _context.Set<LinkType>()
            .FirstOrDefaultAsync(lt => lt.Type == "CategoryPage", ct);

        if (resultLinkType is null)
        {
            resultLinkType = new LinkType("CategoryPage");
            resultLinkType.Activate();
            _context.Set<LinkType>().Add(resultLinkType);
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

            // Пишем причину в стэш + 404/410 → деактивация категории
            try
            {
                var msg = ex.Message ?? "";
                var isNotFound = msg.Contains("404", StringComparison.OrdinalIgnoreCase)
                              || msg.Contains("410", StringComparison.OrdinalIgnoreCase)
                              || msg.Contains("Not Found", StringComparison.OrdinalIgnoreCase);

                var shopName = sourceLink.Shop?.Name ?? "Неизвестный магазин";
                var reason   = isNotFound
                    ? "Категория не найдена (ссылка деактивирована)"
                    : "Ошибка сбора URL: " + TruncateReason(msg);

                _context.Set<ScrapingStashEntry>().Add(
                    new ScrapingStashEntry(sourceLink.Url, shopName, reason));

                if (isNotFound)
                {
                    sourceLink.Deactivate();
                    _logger.LogInformation("Deactivated 404 category: {Url}", sourceLink.Url);
                }
                await _context.SaveChangesAsync(ct);
            }
            catch (Exception saveEx)
            {
                _logger.LogError(saveEx, "Failed to save stash entry for category {Url}", sourceLink.Url);
            }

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
                    resultLinkType.Id,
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

                // В стэш — чтобы было видно ошибку конкретной ссылки
                try
                {
                    var shopName = sourceLink.Shop?.Name ?? "Неизвестный магазин";
                    _context.Set<ScrapingStashEntry>().Add(
                        new ScrapingStashEntry(url, shopName, "Ошибка сохранения ссылки: " + TruncateReason(ex.Message ?? "")));
                    await _context.SaveChangesAsync(ct);
                }
                catch (Exception saveEx)
                {
                    _logger.LogError(saveEx, "Failed to save stash entry for link {Url}", url);
                }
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
        // Фаза 2: характеристики извлекаются из товарных страниц, которые сохранены как CategoryPage.
        var productType = await _context.Set<LinkType>()
            .FirstOrDefaultAsync(lt => lt.Type == "CategoryPage", ct);

        var categoryLinks = await _context.Set<Link>()
            .Include(l => l.Category).ThenInclude(c => c!.Setting)
            .Include(l => l.Shop)
            .Include(l => l.LinkType)
            .Where(l => l.IsActive && (productType == null || l.LinkTypeId == productType.Id))
            .ToListAsync(ct);

        _logger.LogInformation("ScrapeSpecs: {Count} товарных (CategoryPage) ссылок к обработке", categoryLinks.Count);

        return await ScrapeSpecsFromCategoryLinks(categoryLinks, ct);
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

        // Фаза 1: источники — только ProductPage (общие/категорийные страницы)
        var sourceType = await _context.Set<LinkType>()
            .FirstOrDefaultAsync(lt => lt.Type == "ProductPage", ct);
        if (sourceType is not null)
            query = query.Where(l => l.LinkTypeId == sourceType.Id);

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
        var query = _context.Set<Link>()
            .Include(l => l.Category).ThenInclude(c => c!.Setting)
            .Include(l => l.Shop)
            .Include(l => l.LinkType)
            .Where(l => l.IsActive);

        // Фаза 2: товарные страницы сохранены как CategoryPage
        var productType = await _context.Set<LinkType>()
            .FirstOrDefaultAsync(lt => lt.Type == "CategoryPage", ct);
        if (productType is not null)
            query = query.Where(l => l.LinkTypeId == productType.Id);

        if (shopIds.Count > 0)
            query = query.Where(l => shopIds.Contains(l.ShopId));

        if (categoryIds.Count > 0)
            query = query.Where(l => categoryIds.Contains(l.CategoryId));

        var categoryLinks = await query.ToListAsync(ct);

        _logger.LogInformation("ScrapeSpecsFiltered: {Count} CategoryPage links (shops={Shops}, cats={Cats})",
            categoryLinks.Count, string.Join(",", shopIds), string.Join(",", categoryIds));

        return await ScrapeSpecsFromCategoryLinks(categoryLinks, ct);
    }

    // ──────────────────────────────────────────────────────────────
    //  Phase 2 core: collect product URLs from category links,
    //  then scrape specs from each product page
    // ──────────────────────────────────────────────────────────────

    private async Task<ScraperResult> ScrapeSpecsFromCategoryLinks(
        List<Link> categoryLinks, CancellationToken ct)
    {
        // Ensure ProductPage LinkType exists (used as LinkTypeId on Component)
        var productLinkType = await _context.Set<LinkType>()
            .FirstOrDefaultAsync(lt => lt.Type == "ProductPage", ct);

        if (productLinkType is null)
        {
            productLinkType = new LinkType("ProductPage");
            productLinkType.Activate();
            _context.Set<LinkType>().Add(productLinkType);
            await _context.SaveChangesAsync(ct);
        }

        int saved = 0, skipped = 0;
        var errors = new List<string>();

        // CategoryPage-ссылки — это УЖЕ товарные страницы (сохранены Phase 1).
        // Не нужно вызывать CollectProductUrls — работаем напрямую с URL каждой ссылки.
        foreach (var productLink in categoryLinks)
        {
            if (ct.IsCancellationRequested) break;

            var url = productLink.Url;
            if (string.IsNullOrWhiteSpace(url)) { skipped++; continue; }

            // tiraet отдаёт главную страницу если URL без trailing slash
            if (!url.EndsWith('/') && !url.Contains('?') && !url.Contains('#'))
                url += "/";

            try
            {
                var existing = await _context.Set<Component>()
                    .FirstOrDefaultAsync(c => c.Url == url, ct);

                var pageUri    = new Uri(url);
                var shopDomain = productLink.Shop?.Domain;
                var html       = await FetchHtml(url, ct);
                var document   = await ParseHtml(html);

                var name     = ExtractProductName(document);
                var price    = ExtractPrice(document, shopDomain);
                var images   = ExtractImages(document, pageUri, shopDomain);
                var imageUrl = images.Count > 0 ? images[0] : ExtractImageUrl(document, pageUri, shopDomain);
                var specs    = ExtractSpecs(document, shopDomain);

                if (string.IsNullOrWhiteSpace(name))
                {
                    var shopName = productLink.Shop?.Name ?? "Неизвестный магазин";
                    _logger.LogWarning("No product name at {Url}", url);
                    _context.Set<ScrapingStashEntry>().Add(
                        new ScrapingStashEntry(url, shopName, "Не извлечено название товара"));
                    await _context.SaveChangesAsync(ct);
                    skipped++;
                    continue;
                }

                // Filter: require both image and specs; otherwise stash
                var stashReason = (imageUrl == null, specs.Count == 0) switch
                {
                    (true, true)  => "Нет картинки и характеристик",
                    (true, false) => "Нет картинки",
                    (false, true) => "Нет характеристик",
                    _             => null
                };

                if (stashReason is not null)
                {
                    var shopName = productLink.Shop?.Name ?? "Неизвестный магазин";
                    _logger.LogInformation("Stash {Url}: {Reason}", url, stashReason);
                    _context.Set<ScrapingStashEntry>().Add(
                        new ScrapingStashEntry(url, shopName, stashReason));
                    await _context.SaveChangesAsync(ct);
                    skipped++;
                    continue;
                }

                if (existing is not null)
                {
                    existing.SetName(name);
                    existing.SetProductData(price, imageUrl, specs, images);
                    _logger.LogInformation("Updated component: {Name}", name);
                }
                else
                {
                    var component = new Component(
                        productLink.ShopId,
                        productLink.CategoryId,
                        productLinkType.Id,
                        name,
                        url);
                    component.SetProductData(price, imageUrl, specs, images);
                    component.Activate();
                    _context.Set<Component>().Add(component);
                    _logger.LogInformation("Created component: {Name}", name);
                    saved++;
                }

                await _context.SaveChangesAsync(ct);
            }
                catch (Exception ex)
            {
                errors.Add($"[specs] [{url}]: {ex.Message}");
                _logger.LogWarning(ex, "Failed to scrape specs from {Url}", url);

                var msg = ex.Message ?? "";
                var isNotFound = msg.Contains("404", StringComparison.OrdinalIgnoreCase)
                              || msg.Contains("410", StringComparison.OrdinalIgnoreCase)
                              || msg.Contains("Not Found", StringComparison.OrdinalIgnoreCase);

                try
                {
                    var shopName = productLink.Shop?.Name ?? "Неизвестный магазин";
                    var reason   = isNotFound
                        ? "Страница не найдена (ссылка деактивирована)"
                        : "Ошибка: " + TruncateReason(msg);

                    _context.Set<ScrapingStashEntry>().Add(
                        new ScrapingStashEntry(url, shopName, reason));

                    if (isNotFound)
                    {
                        productLink.Deactivate();
                        _logger.LogInformation("Deactivated 404 link: {Url}", url);
                    }

                    await _context.SaveChangesAsync(ct);
                }
                catch (Exception saveEx)
                {
                    _logger.LogError(saveEx, "Failed to save stash entry for {Url}", url);
                }
                skipped++;
            }

            await Task.Delay(300, ct);
        }

        return new ScraperResult(categoryLinks.Count, saved, skipped, errors);
    }

    // Обрезаем сообщение об ошибке, чтобы влезло в varchar колонки стэша
    private static string TruncateReason(string msg)
    {
        var clean = (msg ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
        return clean.Length > 600 ? clean.Substring(0, 600) + "…" : clean;
    }

    // ──────────────────────────────────────────────────────────────
    //  Spec extraction helpers  (dispatch by shop domain from DB)
    // ──────────────────────────────────────────────────────────────

    private static bool DomainContains(string? shopDomain, string keyword) =>
        !string.IsNullOrEmpty(shopDomain) &&
        shopDomain.Contains(keyword, StringComparison.OrdinalIgnoreCase);

    private static readonly HashSet<string> TrashNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "главная", "главная страница", "home", "main", "каталог", "catalog"
    };

    private static string ExtractProductName(IDocument doc)
    {
        // h1#pagetitle first (tiraet/Bitrix), then og:title, then generic selectors
        foreach (var sel in new[]
        {
            "h1#pagetitle", ".topic__heading h1",
            "[itemprop='name']", ".product-title", ".product-name",
            ".item-title", ".goods-title", "h1.title", "h1"
        })
        {
            var el = doc.QuerySelector(sel);
            var text = el?.TextContent?.Trim();
            if (!string.IsNullOrEmpty(text) && !TrashNames.Contains(text))
                return text;
        }

        // Fallback: og:title meta tag
        var og = doc.QuerySelector("meta[property='og:title']")?.GetAttribute("content")?.Trim();
        if (!string.IsNullOrEmpty(og) && !TrashNames.Contains(og))
            return og;

        // Fallback: <title> tag (strip " - купить в магазине..." suffix)
        var title = doc.QuerySelector("title")?.TextContent?.Trim();
        if (!string.IsNullOrEmpty(title) && !TrashNames.Contains(title))
        {
            var dash = title.IndexOf(" - ", StringComparison.Ordinal);
            return dash > 0 ? title[..dash].Trim() : title;
        }

        return "";
    }

    private static decimal? ExtractPrice(IDocument doc, string? shopDomain)
    {
        if (DomainContains(shopDomain, "hi-tech"))
            return ExtractPriceHiTech(doc);

        if (DomainContains(shopDomain, "tiraet"))
            return ExtractPriceTiraet(doc);

        // Generic: try meta[itemprop="price"], then visible price elements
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

    private static string? ExtractImageUrl(IDocument doc, Uri baseUri, string? shopDomain)
    {
        if (DomainContains(shopDomain, "hi-tech"))
        {
            var imgs = ExtractAllImagesHiTech(doc, baseUri);
            return imgs.Count > 0 ? imgs[0] : null;
        }

        if (DomainContains(shopDomain, "tiraet"))
        {
            var imgs = ExtractAllImagesTiraet(doc, baseUri);
            return imgs.Count > 0 ? imgs[0] : null;
        }

        // Generic fallback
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

    private static List<string> ExtractImages(IDocument doc, Uri baseUri, string? shopDomain)
    {
        if (DomainContains(shopDomain, "hi-tech"))
            return ExtractAllImagesHiTech(doc, baseUri);

        if (DomainContains(shopDomain, "tiraet"))
            return ExtractAllImagesTiraet(doc, baseUri);

        // Generic: just wrap the single image
        var single = ExtractImageUrl(doc, baseUri, shopDomain);
        return single is not null ? [single] : [];
    }

    private static Dictionary<string, string> ExtractSpecs(IDocument doc, string? shopDomain)
    {
        if (DomainContains(shopDomain, "hi-tech"))
            return ExtractSpecsHiTech(doc);

        if (DomainContains(shopDomain, "tiraet"))
            return ExtractSpecsTiraet(doc);

        return ExtractSpecsGeneric(doc);
    }

    // ──────────────────────────────────────────────────────────────
    //  hi-tech.md specific extractors
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Parses price from:
    ///   &lt;span id="sec_discounted_price_..." class="ty-price-num"&gt;1&amp;nbsp;199&lt;/span&gt;
    /// Falls back to the first .ty-price-num element.
    /// </summary>
    private static decimal? ExtractPriceHiTech(IDocument doc)
    {
        // Primary: CS-Cart standard span
        var el = doc.QuerySelector("span.ty-price-num[id^='sec_discounted_price_']")
                 ?? doc.QuerySelector("span.ty-price-num");

        // Fallback: common price classes used by CS-Cart themes
        el ??= doc.QuerySelector(".ty-price .ty-price-num")
             ?? doc.QuerySelector(".cm-reload-price")
             ?? doc.QuerySelector("[class*='price'][class*='num']")
             ?? doc.QuerySelector(".price");

        if (el is null) return null;

        // Remove &nbsp; (U+00A0), regular spaces, then keep only digits + decimal sep
        var raw = el.TextContent
            .Replace(" ", "")
            .Replace(" ", "")
            .Trim();
        raw = Regex.Replace(raw, @"[^\d,\.]", "").Replace(",", ".");

        return decimal.TryParse(raw, System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture, out var p) && p > 0 ? p : null;
    }

    /// <summary>
    /// Parses specs from:
    ///   &lt;div id="content_features" class="ty-wysiwyg-content content-features"&gt;
    ///     &lt;div class="ty-product-feature-group"&gt;
    ///       &lt;h3 class="ty-subheader"&gt;Общие&lt;/h3&gt;
    ///       &lt;div class="ty-product-feature"&gt;
    ///         &lt;span class="ty-product-feature__label"&gt;Производитель:&lt;/span&gt;
    ///         &lt;div class="ty-product-feature__value"&gt;ASUS&lt;/div&gt;
    ///       &lt;/div&gt;
    ///     &lt;/div&gt;
    ///   &lt;/div&gt;
    /// Multi-value items (ty-product-feature__multiple-item) are joined with ", ".
    /// Keys are formatted as "Группа > Характеристика".
    /// </summary>
    private static Dictionary<string, string> ExtractSpecsHiTech(IDocument doc)
    {
        var specs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Try both the expected id and a class-based fallback
        var container = doc.QuerySelector("div#content_features")
                     ?? doc.QuerySelector(".content-features")
                     ?? doc.QuerySelector(".ty-wysiwyg-content");

        if (container is null)
            return ExtractSpecsGeneric(doc); // graceful fallback

        // ── Собираем источники характеристик ──
        // Вариант 1: характеристики разбиты на группы (.ty-product-feature-group)
        //   — пример: материнские платы. Каждая группа имеет h3.ty-subheader.
        // Вариант 2: характеристики лежат напрямую в #content_features без групп
        //   — пример: блоки питания. Тогда секцию не задаём, ключи без префикса.
        // Чтобы покрыть оба случая, формируем виртуальный список (group, features):
        //   — если групп нет → одна «группа» = сам контейнер, секция пустая.
        var groups = container.QuerySelectorAll(".ty-product-feature-group");
        var sources = groups.Length > 0
            ? groups.Select(g => new
              {
                  Section  = g.QuerySelector("h3.ty-subheader")?.TextContent.Trim() ?? "",
                  Features = g.QuerySelectorAll(".ty-product-feature")
              }).ToList()
            : [ new
              {
                  Section  = "",
                  Features = container.QuerySelectorAll(".ty-product-feature")
              } ];

        foreach (var src in sources)
        {
            var section = src.Section;

            foreach (var feature in src.Features)
            {
                var label = feature.QuerySelector(".ty-product-feature__label")
                    ?.TextContent.Trim().TrimEnd(':') ?? "";
                if (string.IsNullOrEmpty(label)) continue;

                var valueEl = feature.QuerySelector(".ty-product-feature__value");
                if (valueEl is null) continue;

                // Multiple checkboxed values (e.g. list of supported CPUs)
                // Each .ty-product-feature__multiple-item contains:
                //   <span class="ty-compare-checkbox" title="Matisse">...</span>
                //   <span class="ty-product-feature__prefix"></span>
                //   Matisse
                //   <span class="ty-product-feature__suffix"></span>
                // We want only the title attribute (or the direct text node, not the icon text)
                var multiItems = valueEl.QuerySelectorAll(".ty-product-feature__multiple-item");
                string value;
                if (multiItems.Length > 0)
                {
                    var parts = new List<string>();
                    foreach (var item in multiItems)
                    {
                        // Prefer title attribute on the checkbox span (most reliable)
                        var title = item.QuerySelector(".ty-compare-checkbox")
                                        ?.GetAttribute("title");

                        if (!string.IsNullOrWhiteSpace(title))
                        {
                            parts.Add(title.Trim());
                        }
                        else
                        {
                            // Fallback: strip icon/prefix/suffix spans, keep remaining text
                            foreach (var iconSpan in item.QuerySelectorAll(
                                ".ty-compare-checkbox, .ty-product-feature__prefix, .ty-product-feature__suffix"))
                                iconSpan.Remove();

                            var text = Regex.Replace(item.TextContent, @"\s+", " ").Trim();
                            if (!string.IsNullOrEmpty(text)) parts.Add(text);
                        }
                    }
                    value = string.Join(", ", parts);
                }
                else
                {
                    value = Regex.Replace(valueEl.TextContent, @"\s+", " ").Trim();
                }

                if (string.IsNullOrEmpty(value)) continue;

                var key = string.IsNullOrEmpty(section) ? label : $"{section} > {label}";
                specs.TryAdd(key, value);
            }
        }

        return specs;
    }

    /// <summary>
    /// Extracts all gallery images from a hi-tech.md product page.
    ///
    /// Priority order:
    ///   1. &lt;a id="det_img_link_..."  href="...795/586/..."&gt;  — largest available (795×586)
    ///   2. &lt;img id="det_img_..." src="...624/460/..."&gt;        — medium preview (624×460)
    ///   3. Convert any found thumbnail URL /40/40/ → /624/460/   — mini → medium fallback
    ///   4. og:image meta tag                                      — last resort
    /// </summary>
    private static List<string> ExtractAllImagesHiTech(IDocument doc, Uri baseUri)
    {
        var images = new List<string>();

        // ── Strategy 1: <a id="det_img_link_..."> href — highest quality ──
        // <a id="det_img_link_XXXX_NNN" href="thumbnails/795/586/...">
        foreach (var anchor in doc.QuerySelectorAll("a[id^='det_img_link_']"))
        {
            var href = anchor.GetAttribute("href");
            if (string.IsNullOrEmpty(href)) continue;

            var abs = ToAbsolute(baseUri, href);
            if (!string.IsNullOrEmpty(abs) && !images.Contains(abs))
                images.Add(abs);
        }

        if (images.Count > 0) return images;

        // ── Strategy 2: <img id="det_img_..." src="thumbnails/624/460/..."> ──
        // Id pattern: det_img_XXXX_NNN  (no "_mini" suffix)
        foreach (var img in doc.QuerySelectorAll("img[id^='det_img_']"))
        {
            var id = img.GetAttribute("id") ?? "";
            if (id.Contains("_mini", StringComparison.OrdinalIgnoreCase)) continue;

            var src = img.GetAttribute("src") ?? img.GetAttribute("data-src");
            if (string.IsNullOrEmpty(src)) continue;

            var abs = ToAbsolute(baseUri, src);
            if (!string.IsNullOrEmpty(abs) && !images.Contains(abs))
                images.Add(abs);
        }

        if (images.Count > 0) return images;

        // ── Strategy 3: any ty-pict / cm-image, upgrade URL to 624×460 ──
        foreach (var img in doc.QuerySelectorAll("img[id^='det_img_']"))
        {
            var src = img.GetAttribute("src") ?? img.GetAttribute("data-src");
            if (string.IsNullOrEmpty(src)) continue;

            // Upgrade any thumbnail size to 624/460
            var largeSrc = Regex.Replace(src, @"/thumbnails/\d+/\d+/", "/thumbnails/624/460/");
            var abs = ToAbsolute(baseUri, largeSrc);
            if (!string.IsNullOrEmpty(abs) && !images.Contains(abs))
                images.Add(abs);
        }

        if (images.Count > 0) return images;

        // ── Strategy 4: og:image meta tag ──
        var og = doc.QuerySelector("meta[property='og:image']")?.GetAttribute("content");
        if (!string.IsNullOrEmpty(og)) images.Add(og);

        return images;
    }

    // ──────────────────────────────────────────────────────────────
    //  tiraet.com specific extractors (Bitrix-based site)
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Price на tiraet:
    ///   &lt;div class="price font-bold font_mxs" data-value="1099.07"&gt;
    ///     &lt;span class="price_value"&gt;1 099,1&lt;/span&gt;
    ///   &lt;/div&gt;
    /// Атрибут data-value более надёжен — там точное число без локали.
    /// </summary>
    private static decimal? ExtractPriceTiraet(IDocument doc)
    {
        // Strategy 1: data-value на .price (самый точный)
        var priceEl = doc.QuerySelector(".price[data-value]");
        var dataVal = priceEl?.GetAttribute("data-value");
        if (!string.IsNullOrEmpty(dataVal) && decimal.TryParse(
                dataVal, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var dp) && dp > 0)
            return dp;

        // Strategy 2: meta[itemprop=price] на странице
        var metaPrice = doc.QuerySelector("meta[itemprop='price']")?.GetAttribute("content");
        if (!string.IsNullOrEmpty(metaPrice) && decimal.TryParse(
                metaPrice, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var mp) && mp > 0)
            return mp;

        // Strategy 3: текст из .price_value (может содержать пробелы и запятые)
        var valueEl = doc.QuerySelector(".price_value");
        if (valueEl is not null)
        {
            var raw = Regex.Replace(valueEl.TextContent, @"[^\d,\.]", "")
                           .Replace(",", ".");
            if (decimal.TryParse(raw, System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out var p) && p > 0)
                return p;
        }

        return null;
    }

    /// <summary>
    /// Характеристики tiraet:
    ///   &lt;table class="props_list nbg"&gt;
    ///     &lt;tbody class="js-offers-prop"&gt;
    ///       &lt;tr class="js-prop-replace"&gt;
    ///         &lt;td class="char_name"&gt;
    ///           &lt;span class="js-prop-title"&gt;Модель&lt;/span&gt;
    ///         &lt;/td&gt;
    ///         &lt;td class="char_value"&gt;
    ///           &lt;span class="js-prop-value"&gt;GeForce GT610&lt;/span&gt;
    ///         &lt;/td&gt;
    ///       &lt;/tr&gt;
    /// Группировки нет — плоский список.
    /// </summary>
    private static Dictionary<string, string> ExtractSpecsTiraet(IDocument doc)
    {
        var specs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Контейнер табы характеристик
        var container = doc.QuerySelector("#props .props_list")
                     ?? doc.QuerySelector(".props_list")
                     ?? doc.QuerySelector("#props");

        if (container is null)
            return ExtractSpecsGeneric(doc); // fallback

        // Обходим строки tr.js-prop-replace (или просто все tr с двумя ячейками)
        var rows = container.QuerySelectorAll("tr.js-prop-replace");
        if (rows.Length == 0)
            rows = container.QuerySelectorAll("tr");

        foreach (var row in rows)
        {
            // Имя: внутри td.char_name → span.js-prop-title (или [itemprop=name])
            var nameEl = row.QuerySelector("td.char_name .js-prop-title")
                      ?? row.QuerySelector("td.char_name [itemprop='name']")
                      ?? row.QuerySelector(".js-prop-title")
                      ?? row.QuerySelector("td:first-child");

            // Значение: td.char_value → span.js-prop-value
            var valueEl = row.QuerySelector("td.char_value .js-prop-value")
                       ?? row.QuerySelector("td.char_value [itemprop='value']")
                       ?? row.QuerySelector(".js-prop-value")
                       ?? row.QuerySelector("td:last-child");

            if (nameEl is null || valueEl is null || nameEl == valueEl) continue;

            var key = Regex.Replace(nameEl.TextContent, @"\s+", " ").Trim().TrimEnd(':');
            var val = Regex.Replace(valueEl.TextContent, @"\s+", " ").Trim();

            if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(val)) continue;
            specs.TryAdd(key, val);
        }

        return specs;
    }

    /// <summary>
    /// Изображения tiraet — Bitrix-разметка:
    ///   1. &lt;link itemprop="image" href="/upload/iblock/..."&gt;  — оригинал
    ///   2. &lt;img class="product-detail-gallery__picture" data-src="/upload/resize_cache/.../450_450_.../..."&gt;
    ///   3. Превращаем /resize_cache/.../450_450_.../ в оригинал /iblock/.../
    /// </summary>
    private static List<string> ExtractAllImagesTiraet(IDocument doc, Uri baseUri)
    {
        var images = new List<string>();

        // Strategy 1: link[itemprop=image] — оригиналы без resize
        foreach (var link in doc.QuerySelectorAll("link[itemprop='image']"))
        {
            var href = link.GetAttribute("href");
            if (string.IsNullOrEmpty(href)) continue;
            var abs = ToAbsolute(baseUri, href);
            if (!string.IsNullOrEmpty(abs) && !images.Contains(abs))
                images.Add(abs);
        }
        if (images.Count > 0) return images;

        // Strategy 2: meta[itemprop=image]
        foreach (var m in doc.QuerySelectorAll("meta[itemprop='image']"))
        {
            var content = m.GetAttribute("content");
            if (string.IsNullOrEmpty(content)) continue;
            var abs = ToAbsolute(baseUri, content);
            if (!string.IsNullOrEmpty(abs) && !images.Contains(abs))
                images.Add(abs);
        }
        if (images.Count > 0) return images;

        // Strategy 3: .product-detail-gallery__picture — превращаем resize_cache в оригинал
        foreach (var img in doc.QuerySelectorAll(".product-detail-gallery__picture, img.product-detail-gallery__picture"))
        {
            var src = img.GetAttribute("data-xoriginal")
                   ?? img.GetAttribute("data-src")
                   ?? img.GetAttribute("src");
            if (string.IsNullOrEmpty(src)) continue;

            // /upload/resize_cache/iblock/d20/HASH/450_450_HASH/file.jpg → /upload/iblock/d20/HASH/file.jpg
            var original = Regex.Replace(src,
                @"/upload/resize_cache/iblock/([^/]+)/([^/]+)/\d+_\d+_[^/]+/",
                "/upload/iblock/$1/$2/");

            var abs = ToAbsolute(baseUri, original);
            if (!string.IsNullOrEmpty(abs) && !images.Contains(abs))
                images.Add(abs);
        }
        if (images.Count > 0) return images;

        // Strategy 4: og:image (последний fallback)
        var og = doc.QuerySelector("meta[property='og:image']")?.GetAttribute("content");
        if (!string.IsNullOrEmpty(og)) images.Add(og);

        return images;
    }

    // ──────────────────────────────────────────────────────────────
    //  Generic spec extractor (used as fallback)
    // ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Extracts specs from a product page.
    /// Tries three strategies in order:
    ///   1. &lt;table&gt; rows with 2 cells (key/value)
    ///   2. &lt;dl&gt; dt+dd pairs
    ///   3. Generic div-based key/value blocks
    /// Section headers (rows/cells spanning full width) are used as prefixes.
    /// </summary>
    private static Dictionary<string, string> ExtractSpecsGeneric(IDocument doc)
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

                var fullKey = string.IsNullOrEmpty(section) ? key : $"{section} > {key}";
                specs.TryAdd(fullKey, val);
            }

            if (specs.Count > 3) return specs;
        }

        if (specs.Count > 0) return specs;

        // Strategy 2: <dl>
        foreach (var dl in doc.QuerySelectorAll("dl"))
        {
            IElement? lastDt = null;
            foreach (var child in dl.Children)
            {
                if (child.TagName == "DT")
                    lastDt = child;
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

        // Strategy 4: <strong>Key:</strong> followed by text node (common on CMS-generated pages)
        // Pattern: <strong>Производитель:</strong> ASUS  (inside any block element)
        foreach (var strong in doc.QuerySelectorAll("strong, b"))
        {
            var rawKey = strong.TextContent.Trim().TrimEnd(':');
            if (string.IsNullOrEmpty(rawKey) || rawKey.Length > 60) continue;

            // The value is the text that follows the <strong> inside the same parent
            var parent = strong.ParentElement;
            if (parent is null) continue;

            // Build value from text nodes and inline elements that come after this strong
            var sb = new System.Text.StringBuilder();
            bool found = false;
            foreach (var child in parent.ChildNodes)
            {
                if (!found)
                {
                    if (child == strong) found = true;
                    continue;
                }
                // Stop at the next block element or another strong
                if (child is IElement ce && (ce.TagName is "STRONG" or "B" or "BR" or "P" or "DIV" or "H1" or "H2" or "H3" or "H4"))
                    break;
                var text = child.TextContent.Trim();
                if (!string.IsNullOrEmpty(text)) sb.Append(text).Append(' ');
            }

            var val = sb.ToString().Trim();
            if (!string.IsNullOrEmpty(val) && val.Length < 300)
                specs.TryAdd(rawKey, val);
        }

        return specs;
    }

    // ──────────────────────────────────────────────────────────────
    //  Collect product URLs from a category page
    // ──────────────────────────────────────────────────────────────

    private async Task<List<string>> CollectProductUrls(Link link, CancellationToken ct)
    {
        var html     = await FetchHtml(link.Url, ct);
        var document = await ParseHtml(html);
        var baseUri  = new Uri(link.Url);
        var pattern  = link.Category?.Setting?.Pattern;

        var allSameDomain = ExtractSameDomainLinks(document, baseUri);
        var filtered = allSameDomain
            .Where(u => !SkipSegments.Any(s =>
                u.Contains(s, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        // Strategy 1: regex из БД
        if (!string.IsNullOrWhiteSpace(pattern))
        {
            try
            {
                var rx = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.Compiled);
                var regexMatched = filtered.Where(u => rx.IsMatch(u)).ToList();

                if (regexMatched.Count > 0)
                {
                    var productOnly = regexMatched.Where(LooksLikeProductSlug).ToList();
                    if (productOnly.Count > 0) return productOnly;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Invalid regex pattern '{Pattern}': {Error}", pattern, ex.Message);
            }
        }

        // Strategy 2: рекурсивный обход
        return await CrawlUntilProducts(link.Url, maxDepth: 4, ct);
    }

    /// <summary>
    /// Returns true if the last URL segment looks like a product slug.
    /// Учитывается оба разделителя — дефис (-) и подчёркивание (_):
    ///   hi-tech.md:  materinskaya-plata-asus-prime-b760-plus   (6 дефисов)
    ///   atehno.md:   deepcool-wave-v2-microatx-case-…          (много дефисов)
    ///   tiraet.com:  videokarta_pci_e_2_0_2gb_gddr3_biostar_…  (много подчёркиваний)
    /// Фильтры типа "intel", "lga1700", "sam4", "processory-lga1851" вернут false.
    /// </summary>
    private static bool LooksLikeProductSlug(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return false;
        var segments = uri.AbsolutePath.TrimEnd('/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0) return false;
        var last = segments[^1];
        var separators = last.Count(c => c == '-' || c == '_');
        return separators >= 3 || last.Length > 25;
    }

    /// <summary>
    /// Recursively walks category/filter pages collecting product URLs.
    ///
    /// Algorithm:
    ///   1. Fetch the page, get all links that are strict descendants of currentPath.
    ///   2. Classify each link: PRODUCT (long hyphenated slug) vs FILTER (short slug).
    ///   3. Add all PRODUCT links to the result.
    ///   4. Recurse into each FILTER page to find more products underneath.
    ///   5. NEVER fall back to returning filter URLs as products — that's how /intel ended up in stash.
    /// </summary>
    private async Task<List<string>> CrawlUntilProducts(
        string pageUrl, int maxDepth, CancellationToken ct)
    {
        if (maxDepth <= 0)
        {
            _logger.LogInformation("[Crawl] Max depth reached at {Url}", pageUrl);
            return [];
        }

        string html;
        try
        {
            html = await FetchHtml(pageUrl, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[Crawl] FetchHtml failed for {Url}", pageUrl);
            return [];
        }

        var doc         = await ParseHtml(html);
        var baseUri     = new Uri(pageUrl);
        var currentPath = baseUri.AbsolutePath.TrimEnd('/');

        var allLinks = ExtractSameDomainLinks(doc, baseUri);

        // Keep only strict descendants of currentPath (prevents wandering into sibling categories)
        var descendants = allLinks
            .Where(u => !SkipSegments.Any(s => u.Contains(s, StringComparison.OrdinalIgnoreCase)))
            .Where(u =>
            {
                if (!Uri.TryCreate(u, UriKind.Absolute, out var uri)) return false;
                var path = uri.AbsolutePath.TrimEnd('/');
                // Must START WITH currentPath + "/" (strict sub-path, not sibling)
                return path.Length > currentPath.Length
                       && path.StartsWith(currentPath + "/", StringComparison.OrdinalIgnoreCase);
            })
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (descendants.Count == 0)
        {
            _logger.LogInformation("[Crawl] No descendants at {Url}", pageUrl);
            return [];
        }

        // Classify by slug shape
        var productCandidates = descendants.Where(LooksLikeProductSlug).ToList();
        var filterCandidates  = descendants.Where(u => !LooksLikeProductSlug(u)).ToList();

        _logger.LogInformation(
            "[Crawl] {Url}: {Products} product-like + {Filters} filter-like links (depth={D})",
            pageUrl, productCandidates.Count, filterCandidates.Count, maxDepth);

        var products = new HashSet<string>(productCandidates, StringComparer.OrdinalIgnoreCase);

        // Recurse into filter pages to discover more products underneath
        if (maxDepth > 1 && filterCandidates.Count > 0)
        {
            foreach (var filterUrl in filterCandidates)
            {
                if (ct.IsCancellationRequested) break;
                try
                {
                    var subProducts = await CrawlUntilProducts(filterUrl, maxDepth - 1, ct);
                    foreach (var p in subProducts) products.Add(p);
                    await Task.Delay(200, ct);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "[Crawl] Failed at filter {Url}", filterUrl);
                }
            }
        }

        _logger.LogInformation("[Crawl] {Url} → {Count} products total", pageUrl, products.Count);
        return [.. products];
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

            // Strip query string and fragment, keep trailing slash
            var clean = uri.GetLeftPart(UriPartial.Path);
            if (!clean.EndsWith('/')) clean += "/";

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
        request.Headers.Add("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,image/avif,image/webp,*/*;q=0.8");
        request.Headers.Add("Accept-Language", "ru-RU,ru;q=0.9,ro;q=0.8,en;q=0.7");
        request.Headers.Add("Accept-Encoding", "gzip, deflate, br");
        request.Headers.Add("Cache-Control", "no-cache");
        request.Headers.Add("Pragma", "no-cache");
        request.Headers.Add("Upgrade-Insecure-Requests", "1");
        request.Headers.Add("Sec-Fetch-Dest", "document");
        request.Headers.Add("Sec-Fetch-Mode", "navigate");
        request.Headers.Add("Sec-Fetch-Site", "none");
        request.Headers.Add("Sec-Fetch-User", "?1");

        // Referer = корень того же домена. Bitrix часто требует этого для 200.
        try
        {
            var u = new Uri(url);
            request.Headers.Add("Referer", $"{u.Scheme}://{u.Host}/");
        }
        catch { /* ignore */ }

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
