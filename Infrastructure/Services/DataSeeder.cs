using Domain.Entities.ForLink;
using Infrastructure_Scrapper.DAL;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure_Scrapper.Services;

public static class DataSeeder
{
    public static async Task SeedAsync(ServiceDbContext db)
    {
        // Already seeded with all 148 category links?
        var categoryPageType = await db.Set<LinkType>()
            .FirstOrDefaultAsync(lt => lt.Type == "CategoryPage");
        if (categoryPageType is not null)
        {
            var catLinkCount = await db.Set<Link>()
                .CountAsync(l => l.LinkTypeId == categoryPageType.Id);
            if (catLinkCount >= 148) return;
        }

        // Clean everything and reseed
        db.Set<Link>().RemoveRange(await db.Set<Link>().ToListAsync());
        db.Set<Component>().RemoveRange(await db.Set<Component>().ToListAsync());
        db.Set<Category>().RemoveRange(await db.Set<Category>().ToListAsync());
        db.Set<Setting>().RemoveRange(await db.Set<Setting>().ToListAsync());
        db.Set<Shop>().RemoveRange(await db.Set<Shop>().ToListAsync());
        db.Set<LinkType>().RemoveRange(await db.Set<LinkType>().ToListAsync());
        await db.SaveChangesAsync();

        // ─────────────────────────────────────────────
        // 1. LinkTypes
        //    CategoryPage — source links (added manually / seeded)
        //    ProductPage  — scraped product links (created by ScraperService)
        // ─────────────────────────────────────────────
        var ltCategory = new LinkType("CategoryPage");  ltCategory.Activate();
        var ltProduct  = new LinkType("ProductPage");   ltProduct.Activate();
        db.Set<LinkType>().AddRange(ltCategory, ltProduct);
        await db.SaveChangesAsync();

        // ─────────────────────────────────────────────
        // 2. Settings — regex patterns applied to URLs
        //
        //  The scraper uses two-stage filtering:
        //    1) URL-depth: link path deeper than category URL   (preferred)
        //    2) Regex fallback: for shops with different URL structure
        //
        //  Pattern format: standard .NET regex applied to the full URL.
        //  Empty = depth-only filter.
        // ─────────────────────────────────────────────
        // Patterns match full product URL.
        //
        // Two alternative formats (separated by |):
        //   1) /products?/[slug-with-keywords]  — for shops like atehno.md (/products/slug)
        //      The slug must contain category-specific keywords so we don't mix categories.
        //   2) /category-keyword/[subpath]/slug  — for shops where category name is in the path
        //      (xstore.md, enter.online, darwin.md, etc.)
        //
        // Scraper tries regex first; falls back to URL-depth filter.
        var patterns = new Dictionary<string, string>
        {
            // ── Case / Korpus ──────────────────────────────────────────────
            ["Case"] =
                @"/products?/[^/?#]*(korpus|case|carcas|carcase|tower|midi|mini.itx|atx|nzxt|fractal|phanteks|be.quiet|aerocool|deepcool.matrexx|cooler.master.masterbox)[^/?#]*$" +
                @"|/(korpus|case|carcas|carcase|cases)[^/]*/[^/?#]+$",

            // ── CPU / Processor ────────────────────────────────────────────
            ["CPU"] =
                @"/products?/[^/?#]*(ryzen|core.i\d|i\d-\d{4,}|intel.core|amd.ryzen|procesor|processor|cpu|athlon|pentium|celeron)[^/?#]*$" +
                @"|/(processor|protsessor|cpu|procesor|procesoare)[^/]*/[^/?#]+$",

            // ── GPU / Video card ───────────────────────────────────────────
            ["GPU"] =
                @"/products?/[^/?#]*(rtx.?\d{4}|gtx.?\d{4}|rx.?\d{4}|radeon|geforce|quadro|arc.?a\d|placa.video|videokart|vga)[^/?#]*$" +
                @"|/(videokart|videocard|vga|placa.video|placavideo|gpu)[^/]*/[^/?#]+$",

            // ── Motherboard ────────────────────────────────────────────────
            ["Motherboard"] =
                @"/products?/[^/?#]*(b\d{3}[mk]?|z\d{3}|x\d{3}|h\d{3}|a\d{3}|lga\d{4}|am[45]|tr4|motherboard|mainboard|materinsk|placa.de.baza)[^/?#]*$" +
                @"|/(materinsk|mainboard|motherboard|placa.de.baza|placi.de.baza)[^/]*/[^/?#]+$",

            // ── CPU Cooling ────────────────────────────────────────────────
            ["Cooling"] =
                @"/products?/[^/?#]*(cooler|kuler|cooling|racire|noctua|deepcool|be.quiet|thermalright|thermaltake|arctic|aio|\d{3}mm.?aio|liquid.cool|water.cool)[^/?#]*$" +
                @"|/(kuler|cooler|racire|cooling|sistemy.ohlazhdeniya|svo)[^/]*/[^/?#]+$",

            // ── PSU / Power Supply ─────────────────────────────────────────
            ["PSU"] =
                @"/products?/[^/?#]*(\d{3,4}.?w|watt|psu|sursa|blok.pit|power.supply|seasonic|corsair.r[mx]|evga.g\d|be.quiet.straight|xpg.core)[^/?#]*$" +
                @"|/(blok.pit|psu|sursa|power.supply|istochnik)[^/]*/[^/?#]+$",

            // ── RAM / Memory ───────────────────────────────────────────────
            ["RAM"] =
                @"/products?/[^/?#]*(ddr[45]|dimm|so.dimm|memorie|pamyat|memory|ram|\d{1,3}gb.?\d{4}mhz|corsair.vengeance|kingston.fury|g.skill)[^/?#]*$" +
                @"|/(pamyat|memorie|ram|memory|operativn)[^/]*/[^/?#]+$",

            // ── Storage HDD ────────────────────────────────────────────────
            ["StorageHDD"] =
                @"/products?/[^/?#]*(hdd|hard.driv|hard.disk|\d+tb.?\d{4}rpm|seagate|toshiba.?\d+tb|wd.?(red|blue|green|purple|gold))[^/?#]*$" +
                @"|/(zhestk|hdd|hard.driv|unitati.de.stocare)[^/]*/[^/?#]+$",

            // ── Storage SSD ────────────────────────────────────────────────
            ["StorageSSD"] =
                @"/products?/[^/?#]*(ssd|nvme|m\.2|solid.state|samsung.?(870|980|990)|kingston.a\d+|wd.?(sn|blue.sn)|crucial.p\d)[^/?#]*$" +
                @"|/(ssd|solid.state|nakopitel)[^/]*/[^/?#]+$",
        };

        var settings = new Dictionary<string, Setting>();
        foreach (var (key, pat) in patterns)
        {
            var s = new Setting(pat);
            s.Activate();
            db.Set<Setting>().Add(s);
            settings[key] = s;
        }
        await db.SaveChangesAsync();

        // ─────────────────────────────────────────────
        // 3. Categories
        // ─────────────────────────────────────────────
        var cats = new Dictionary<string, Category>
        {
            ["Case"]        = new Category("Case",        settings["Case"].Id),
            ["CPU"]         = new Category("CPU",         settings["CPU"].Id),
            ["GPU"]         = new Category("GPU",         settings["GPU"].Id),
            ["Motherboard"] = new Category("Motherboard", settings["Motherboard"].Id),
            ["Cooling"]     = new Category("Cooling",     settings["Cooling"].Id),
            ["PSU"]         = new Category("PSU",         settings["PSU"].Id),
            ["RAM"]         = new Category("RAM",         settings["RAM"].Id),
            ["StorageHDD"]  = new Category("Storage HDD", settings["StorageHDD"].Id),
            ["StorageSSD"]  = new Category("Storage SSD", settings["StorageSSD"].Id),
        };
        foreach (var c in cats.Values) { c.Activate(); db.Set<Category>().Add(c); }
        await db.SaveChangesAsync();

        // ─────────────────────────────────────────────
        // 4. Shops
        // ─────────────────────────────────────────────
        var shopData = new (string Name, string Domain)[]
        {
            ("tiraet",      "https://tiraet.com/"),
            ("xstore",      "https://xstore.md/ru"),
            ("hi-tech",     "https://hi-tech.md/"),
            ("enter",       "https://enter.online/ru"),
            ("darwin",      "https://darwin.md/ru"),
            ("smart",       "https://www.smart.md/"),
            ("neocomputer", "https://neocomputer.md/ru"),
            ("fantastic",   "https://www.fantastic.md/ru"),
            ("pandashop",   "https://www.pandashop.md/"),
            ("bomba",       "https://bomba.md/ru/"),
            ("ultra",       "https://ultra.md/ru"),
            ("prime-pc",    "https://prime-pc.md/"),
            ("geek",        "https://geek.md/"),
            ("atehno",      "https://atehno.md/"),
            ("foxmart",     "https://www.foxmart.md/"),
            ("wildmart",    "https://wildmart.md/"),
            ("tehnoparc",   "https://tehnoparc.md/ru/"),
            ("smadshop",    "https://smadshop.md/"),
            ("optim",       "https://optim.md/ru/"),
        };

        var shops = new Dictionary<string, Shop>();
        foreach (var (name, domain) in shopData)
        {
            var shop = new Shop(name, domain);
            shop.Activate();
            db.Set<Shop>().Add(shop);
            shops[name] = shop;
        }
        await db.SaveChangesAsync();

        // ─────────────────────────────────────────────
        // 5. Category-page Links (source URLs for scraping)
        // ─────────────────────────────────────────────
        var linkRows = new List<(string Shop, string Cat, string Url)>
        {
            // ── CASE ──────────────────────────────────────────────────────────
            ("tiraet",      "Case", "https://tiraet.com/catalog/Komplektujuschie/komplektujuschie/Korpusa/"),
            ("xstore",      "Case", "https://xstore.md/ru/komplektuyushhie-pk/korpusa"),
            ("hi-tech",     "Case", "https://hi-tech.md/kompyuternaya-tehnika/komplektuyuschie/korpusa/"),
            ("enter",       "Case", "https://enter.online/ru/kompyutery/corpusy"),
            ("darwin",      "Case", "https://darwin.md/ru/komponenty-pc/korpusy"),
            ("smart",       "Case", "https://www.smart.md/ru/carcase-pc"),
            ("neocomputer", "Case", "https://neocomputer.md/ru/pk-i-komponenty/komponenty/korpusa"),
            ("fantastic",   "Case", "https://www.fantastic.md/ru/category/componente-pc/carcase-pc/143"),
            ("pandashop",   "Case", "https://www.pandashop.md/ru/catalog/electronics/orgtech/pc_components/cases/"),
            ("bomba",       "Case", "https://bomba.md/ru/category/korpusa-dlya-kompyuterov-672285/"),
            ("ultra",       "Case", "https://ultra.md/ru/category/cases"),
            ("prime-pc",    "Case", "https://prime-pc.md/catalog/korpusa"),
            ("geek",        "Case", "https://geek.md/kompyuternaya-tehnika/komplektuyushie-dlya-pk/korpusa"),
            ("atehno",      "Case", "https://atehno.md/catalog/cases-687"),
            ("foxmart",     "Case", "https://www.foxmart.md/Products/List/6"),
            ("wildmart",    "Case", "https://wildmart.md/index.php?route=product/category&path=60_876"),
            ("tehnoparc",   "Case", "https://tehnoparc.md/ru/catalog/kompyuteri-i-periferiya/komplektuyushie/korpusa-dlya-kompyutera/"),
            ("smadshop",    "Case", "https://smadshop.md/kompyuternaya-tehnika/korpusa/"),
            ("optim",       "Case", "https://optim.md/ru/cat/computer-components/cases-computer-components/"),

            // ── CPU ───────────────────────────────────────────────────────────
            ("tiraet",      "CPU", "https://tiraet.com/catalog/Komplektujuschie/komplektujuschie/processory/"),
            ("xstore",      "CPU", "https://xstore.md/ru/komplektuyushhie-pk/processory"),
            ("hi-tech",     "CPU", "https://hi-tech.md/kompyuternaya-tehnika/komplektuyuschie/processory/"),
            ("enter",       "CPU", "https://enter.online/ru/kompyutery/cpu"),
            ("darwin",      "CPU", "https://darwin.md/ru/komponenty-pc/cpu"),
            ("smart",       "CPU", "https://www.smart.md/ru/procesoare"),
            ("neocomputer", "CPU", "https://neocomputer.md/ru/pk-i-komponenty/komponenty/protsessory"),
            ("fantastic",   "CPU", "https://www.fantastic.md/ru/category/componente-pc/procesoare/132"),
            ("pandashop",   "CPU", "https://www.pandashop.md/ru/catalog/electronics/orgtech/pc_components/processors/"),
            ("bomba",       "CPU", "https://bomba.md/ru/category/protsessoryi-kompyuternyie-672288/"),
            ("ultra",       "CPU", "https://ultra.md/ru/category/cpu"),
            ("prime-pc",    "CPU", "https://prime-pc.md/catalog/protsessory-intel"),
            ("prime-pc",    "CPU", "https://prime-pc.md/catalog/protsessory-amd"),
            ("geek",        "CPU", "https://geek.md/kompyuternaya-tehnika/komplektuyushie-dlya-pk/processory"),
            ("atehno",      "CPU", "https://atehno.md/catalog/cpu-710"),
            ("foxmart",     "CPU", "https://www.foxmart.md/Products/List/1628"),
            ("wildmart",    "CPU", "https://wildmart.md/index.php?route=product/category&path=60_117_656"),
            ("tehnoparc",   "CPU", "https://tehnoparc.md/ru/catalog/kompyuteri-i-periferiya/komplektuyushie/processori/"),
            ("smadshop",    "CPU", "https://smadshop.md/kompyuternaya-tehnika/processory/"),
            ("optim",       "CPU", "https://optim.md/ru/cat/computer-components/cpu-computer-components/"),

            // ── GPU ───────────────────────────────────────────────────────────
            ("tiraet",      "GPU", "https://tiraet.com/catalog/Komplektujuschie/komplektujuschie/videokarty/"),
            ("xstore",      "GPU", "https://xstore.md/ru/komplektuyushhie-pk/videokarty"),
            ("hi-tech",     "GPU", "https://hi-tech.md/kompyuternaya-tehnika/komplektuyuschie/videokarty/"),
            ("enter",       "GPU", "https://enter.online/ru/kompyutery/videokarta"),
            ("darwin",      "GPU", "https://darwin.md/ru/komponenty-pc/videokarty"),
            ("smart",       "GPU", "https://www.smart.md/ru/placi-video-pc-si-laptop"),
            ("neocomputer", "GPU", "https://neocomputer.md/ru/pk-i-komponenty/komponenty/videokarty"),
            ("fantastic",   "GPU", "https://www.fantastic.md/ru/category/componente-pentru-gameri/placa-video/958"),
            ("pandashop",   "GPU", "https://www.pandashop.md/ru/catalog/electronics/orgtech/pc_components/vga_cards/"),
            ("bomba",       "GPU", "https://bomba.md/ru/category/videokartyi-672284/"),
            ("ultra",       "GPU", "https://ultra.md/ru/category/vga-cards"),
            ("prime-pc",    "GPU", "https://prime-pc.md/catalog/videokarty"),
            ("geek",        "GPU", "https://geek.md/kompyuternaya-tehnika/komplektuyushie-dlya-pk/videokarty"),
            ("atehno",      "GPU", "https://atehno.md/catalog/vga-769"),
            ("foxmart",     "GPU", "https://www.foxmart.md/Products/List/1629/1"),
            ("wildmart",    "GPU", "https://wildmart.md/index.php?route=product/category&path=60_117_643"),
            ("tehnoparc",   "GPU", "https://tehnoparc.md/ru/catalog/kompyuteri-i-periferiya/komplektuyushie/videokarti/"),
            ("smadshop",    "GPU", "https://smadshop.md/kompyuternaya-tehnika/videokarty-dlya-igr-noutbuka-cena/"),
            ("optim",       "GPU", "https://optim.md/ru/cat/computer-components/vga-cards-computer-components/"),

            // ── Motherboard ───────────────────────────────────────────────────
            ("tiraet",      "Motherboard", "https://tiraet.com/catalog/Komplektujuschie/komplektujuschie/materinskie-platy/"),
            ("xstore",      "Motherboard", "https://xstore.md/ru/komplektuyushhie-pk/materinskie-platy"),
            ("hi-tech",     "Motherboard", "https://hi-tech.md/kompyuternaya-tehnika/komplektuyuschie/materinskie-platy/"),
            ("enter",       "Motherboard", "https://enter.online/ru/kompyutery/materinskie-platy"),
            ("darwin",      "Motherboard", "https://darwin.md/ru/komponenty-pc/materinskie-platy"),
            ("smart",       "Motherboard", "https://www.smart.md/ru/placi-de-baza"),
            ("neocomputer", "Motherboard", "https://neocomputer.md/ru/pk-i-komponenty/komponenty/materinskiye-platy"),
            ("fantastic",   "Motherboard", "https://www.fantastic.md/ru/category/componente-pc/placi-de-baza/134"),
            ("pandashop",   "Motherboard", "https://www.pandashop.md/ru/catalog/electronics/orgtech/pc_components/motherboards/"),
            ("bomba",       "Motherboard", "https://bomba.md/ru/category/materinskie-platyi-672290/"),
            ("ultra",       "Motherboard", "https://ultra.md/ru/category/mainboards"),
            ("prime-pc",    "Motherboard", "https://prime-pc.md/catalog/materinskie-platy-pod-amd"),
            ("prime-pc",    "Motherboard", "https://prime-pc.md/catalog/materinskie-platy-pod-intel"),
            ("geek",        "Motherboard", "https://geek.md/kompyuternaya-tehnika/komplektuyushie-dlya-pk/materinskie-platy"),
            ("atehno",      "Motherboard", "https://atehno.md/catalog/mainboards-735"),
            ("foxmart",     "Motherboard", "https://www.foxmart.md/Products/List/34"),
            ("wildmart",    "Motherboard", "https://wildmart.md/index.php?route=product/category&path=60_117_655"),
            ("tehnoparc",   "Motherboard", "https://tehnoparc.md/ru/catalog/kompyuteri-i-periferiya/komplektuyushie/materinskie-plati/"),
            ("smadshop",    "Motherboard", "https://smadshop.md/kompyuternaya-tehnika/materinskie-platy/"),
            ("optim",       "Motherboard", "https://optim.md/ru/cat/computer-components/mainboards-computer-components/"),

            // ── Cooling ───────────────────────────────────────────────────────
            ("tiraet",      "Cooling", "https://tiraet.com/catalog/Komplektujuschie/komplektujuschie/ventiljator/"),
            ("xstore",      "Cooling", "https://xstore.md/ru/komplektuyushhie-pk/oxlazdenie"),
            ("hi-tech",     "Cooling", "https://hi-tech.md/kompyuternaya-tehnika/komplektuyuschie/sistemy-ohlazhdeniya/"),
            ("enter",       "Cooling", "https://enter.online/ru/kompyutery/culer"),
            ("darwin",      "Cooling", "https://darwin.md/ru/komponenty-pc/kulery"),
            ("smart",       "Cooling", "https://www.smart.md/ru/coolere"),
            ("neocomputer", "Cooling", "https://neocomputer.md/ru/pk-i-komponenty/komponenty/kulery-dlya-protsessora"),
            ("fantastic",   "Cooling", "https://www.fantastic.md/ru/category/componente-pc/sisteme-de-racire/133"),
            ("pandashop",   "Cooling", "https://www.pandashop.md/ru/catalog/electronics/orgtech/pc_components/cooling_systems/"),
            ("bomba",       "Cooling", "https://bomba.md/ru/category/sistemyi-ohlajdeniya-672289/"),
            ("ultra",       "Cooling", "https://ultra.md/ru/category/cpu-coolers"),
            ("prime-pc",    "Cooling", "https://prime-pc.md/catalog/kulery-dlya-protsessora"),
            ("geek",        "Cooling", "https://geek.md/kompyuternaya-tehnika/komplektuyushie-dlya-pk/kulery-i-svo-dlya-processora"),
            ("atehno",      "Cooling", "https://atehno.md/catalog/cpu-coolers-725"),
            ("wildmart",    "Cooling", "https://wildmart.md/index.php?route=product/category&path=60_117_654"),
            ("tehnoparc",   "Cooling", "https://tehnoparc.md/ru/catalog/kompyuteri-i-periferiya/komplektuyushie/sistemi-ohlazhdeniya/kulery/"),
            ("tehnoparc",   "Cooling", "https://tehnoparc.md/ru/catalog/kompyuteri-i-periferiya/komplektuyushie/sistemi-ohlazhdeniya/vodyanoe-okhlazhdenie/"),
            ("smadshop",    "Cooling", "https://smadshop.md/kompyuternaya-tehnika/sistema-ohlazhdeniya-pk/"),
            ("optim",       "Cooling", "https://optim.md/ru/cat/computer-components/cpu-coolers-computer-components/"),

            // ── PSU ───────────────────────────────────────────────────────────
            ("tiraet",      "PSU", "https://tiraet.com/catalog/Komplektujuschie/komplektujuschie/bloki-pitaniya/"),
            ("xstore",      "PSU", "https://xstore.md/ru/komplektuyushhie-pk/bloki-pitaniya"),
            ("hi-tech",     "PSU", "https://hi-tech.md/kompyuternaya-tehnika/komplektuyuschie/bloki-pitaniya/"),
            ("enter",       "PSU", "https://enter.online/ru/kompyutery/bloki-pitaniya"),
            ("darwin",      "PSU", "https://darwin.md/ru/komponenty-pc/bloki-pitaniya"),
            ("smart",       "PSU", "https://www.smart.md/ru/surse-de-alimentare"),
            ("neocomputer", "PSU", "https://neocomputer.md/ru/pk-i-komponenty/komponenty/bloki-pitaniya"),
            ("fantastic",   "PSU", "https://www.fantastic.md/ru/category/componente-pc/surse-de-alimentare/136"),
            ("pandashop",   "PSU", "https://www.pandashop.md/ru/catalog/electronics/orgtech/pc_components/power_supply/"),
            ("bomba",       "PSU", "https://bomba.md/ru/category/bloki-pitaniya-672291/"),
            ("ultra",       "PSU", "https://ultra.md/ru/category/power-supply"),
            ("prime-pc",    "PSU", "https://prime-pc.md/catalog/bloki-pitaniya"),
            ("geek",        "PSU", "https://geek.md/kompyuternaya-tehnika/komplektuyushie-dlya-pk/bloki-pitaniya"),
            ("atehno",      "PSU", "https://atehno.md/catalog/psu-756"),
            ("foxmart",     "PSU", "https://www.foxmart.md/Products/List/1631"),
            ("wildmart",    "PSU", "https://wildmart.md/index.php?route=product/category&path=60_117_645"),
            ("tehnoparc",   "PSU", "https://tehnoparc.md/ru/catalog/kompyuteri-i-periferiya/komplektuyushie/bloki-pitaniya/"),
            ("smadshop",    "PSU", "https://smadshop.md/kompyuternaya-tehnika/bloki-pitaniya/"),
            ("optim",       "PSU", "https://optim.md/ru/cat/computer-components/psu-computer-components/"),

            // ── RAM ───────────────────────────────────────────────────────────
            ("tiraet",      "RAM", "https://tiraet.com/catalog/Komplektujuschie/komplektujuschie/moduli-pamjati/"),
            ("xstore",      "RAM", "https://xstore.md/ru/komplektuyushhie-pk/operativnaya-pamyat"),
            ("hi-tech",     "RAM", "https://hi-tech.md/kompyuternaya-tehnika/komplektuyuschie/moduli-pamyati/"),
            ("enter",       "RAM", "https://enter.online/ru/kompyutery/operativnaya-pamiati"),
            ("darwin",      "RAM", "https://darwin.md/ru/komponenty-pc/ram"),
            ("smart",       "RAM", "https://www.smart.md/ru/memorie-ram"),
            ("neocomputer", "RAM", "https://neocomputer.md/ru/pk-i-komponenty/komponenty/operativnaya-pamya"),
            ("fantastic",   "RAM", "https://www.fantastic.md/ru/category/componente-pc/memorii-operative/135"),
            ("pandashop",   "RAM", "https://www.pandashop.md/ru/catalog/electronics/orgtech/pc_components/ram/"),
            ("bomba",       "RAM", "https://bomba.md/ru/category/operativnaya-pamyat-672293/"),
            ("ultra",       "RAM", "https://ultra.md/ru/category/ram"),
            ("prime-pc",    "RAM", "https://prime-pc.md/catalog/operativnaya-pamyat"),
            ("geek",        "RAM", "https://geek.md/kompyuternaya-tehnika/komplektuyushie-dlya-pk/operativnaya-pamyat-ram"),
            ("atehno",      "RAM", "https://atehno.md/catalog/ram-754"),
            ("foxmart",     "RAM", "https://www.foxmart.md/Products/List/1635"),
            ("wildmart",    "RAM", "https://wildmart.md/index.php?route=product/category&path=60_117_644"),
            ("tehnoparc",   "RAM", "https://tehnoparc.md/ru/catalog/kompyuteri-i-periferiya/komplektuyushie/operativnaya-pamyat/"),
            ("smadshop",    "RAM", "https://smadshop.md/kompyuternaya-tehnika/operativnaya-pamyat/"),
            ("optim",       "RAM", "https://optim.md/ru/cat/computer-components/ram-computer-components/"),

            // ── Storage HDD ───────────────────────────────────────────────────
            ("tiraet",      "StorageHDD", "https://tiraet.com/catalog/Komplektujuschie/komplektujuschie/zhestkie-diski/"),
            ("hi-tech",     "StorageHDD", "https://hi-tech.md/kompyuternaya-tehnika/komplektuyuschie/nakopitel-hdd/"),
            ("enter",       "StorageHDD", "https://enter.online/ru/kompyutery/ustroistva-hranenia/hdd-nakopiteli"),
            ("darwin",      "StorageHDD", "https://darwin.md/ru/komponenty-pc/ustroistva-hranenia/hdd"),
            ("smart",       "StorageHDD", "https://www.smart.md/ru/memorie-hdd"),
            ("neocomputer", "StorageHDD", "https://neocomputer.md/ru/pk-i-komponenty/komponenty/nakopiteli-hdd"),
            ("fantastic",   "StorageHDD", "https://www.fantastic.md/ru/category/componente-pc/unitati-de-stocare-hdd/139"),
            ("pandashop",   "StorageHDD", "https://www.pandashop.md/ru/catalog/electronics/orgtech/pc_components/hard_drives/"),
            ("bomba",       "StorageHDD", "https://bomba.md/ru/category/jestkie-diski-672294/"),
            ("ultra",       "StorageHDD", "https://ultra.md/ru/category/storage-hdd"),
            ("prime-pc",    "StorageHDD", "https://prime-pc.md/catalog/vnutrennie-hdd"),
            ("geek",        "StorageHDD", "https://geek.md/kompyuternaya-tehnika/komplektuyushie-dlya-pk/vnutrennie-zhestkie-diski-hdd"),
            ("atehno",      "StorageHDD", "https://atehno.md/catalog/hdd-732"),
            ("wildmart",    "StorageHDD", "https://wildmart.md/index.php?route=product/category&path=60_117_642"),
            ("tehnoparc",   "StorageHDD", "https://tehnoparc.md/ru/catalog/kompyuteri-i-periferiya/komplektuyushie/zhestkie-diski-i-aksessuari/zhestkie-diski/"),
            ("smadshop",    "StorageHDD", "https://smadshop.md/kompyuternaya-tehnika/zhiostkie-diski-kupit/"),
            ("optim",       "StorageHDD", "https://optim.md/ru/cat/computer-components/storage-hdd-computer-components/"),

            // ── Storage SSD ───────────────────────────────────────────────────
            ("tiraet",      "StorageSSD", "https://tiraet.com/catalog/Komplektujuschie/komplektujuschie/zhestkie-diski-ssd/"),
            ("hi-tech",     "StorageSSD", "https://hi-tech.md/kompyuternaya-tehnika/komplektuyuschie/nakopitel-ssd/"),
            ("enter",       "StorageSSD", "https://enter.online/ru/kompyutery/ustroistva-hranenia/ssd-nakopiteli"),
            ("darwin",      "StorageSSD", "https://darwin.md/ru/komponenty-pc/ustroistva-hranenia/ssd"),
            ("smart",       "StorageSSD", "https://www.smart.md/ru/memorie-ssd"),
            ("neocomputer", "StorageSSD", "https://neocomputer.md/ru/pk-i-komponenty/komponenty/nakopiteli-ssd"),
            ("fantastic",   "StorageSSD", "https://www.fantastic.md/ru/category/componente-pc/ssd-discuri/928"),
            ("pandashop",   "StorageSSD", "https://www.pandashop.md/ru/catalog/electronics/orgtech/pc_components/ssd_drives/"),
            ("bomba",       "StorageSSD", "https://bomba.md/ru/category/nakopiteli-ssd-822685/"),
            ("ultra",       "StorageSSD", "https://ultra.md/ru/category/storage-ssd"),
            ("prime-pc",    "StorageSSD", "https://prime-pc.md/catalog/ssd"),
            ("geek",        "StorageSSD", "https://geek.md/kompyuternaya-tehnika/komplektuyushie-dlya-pk/vnutrennie-nakopiteli-ssd"),
            ("atehno",      "StorageSSD", "https://atehno.md/catalog/ssd-761"),
            ("wildmart",    "StorageSSD", "https://wildmart.md/index.php?route=product/category&path=60_117_899"),
            ("tehnoparc",   "StorageSSD", "https://tehnoparc.md/ru/catalog/kompyuteri-i-periferiya/komplektuyushie/tverdotelnye-nakopiteli-ssd/"),
            ("smadshop",    "StorageSSD", "https://smadshop.md/kompyuternaya-tehnika/ssd-nakopiteli/"),
            ("optim",       "StorageSSD", "https://optim.md/ru/cat/computer-components/storage-ssd-computer-components/"),
        };

        var seen = new HashSet<(Guid shopId, string url)>();
        foreach (var (shopName, catKey, url) in linkRows)
        {
            if (!shops.TryGetValue(shopName, out var shop)) continue;
            if (!seen.Add((shop.Id, url))) continue;

            var link = new Link(shop.Id, cats[catKey].Id, ltCategory.Id, url);
            link.Activate();
            db.Set<Link>().Add(link);
        }

        await db.SaveChangesAsync();
    }
}
