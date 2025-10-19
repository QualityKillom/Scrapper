using Domain.ValueObject;
using HtmlAgilityPack;
using Infrastructure.DAL;
using Microsoft.EntityFrameworkCore;

namespace ServiceScrapper.Controller
{
    public abstract class BaseController
    {
        protected readonly ServiceDbContext _context;
        protected readonly HttpClient _httpClient;

        protected BaseController(ServiceDbContext context)
        {
            _context = context;
            _httpClient = new HttpClient
            {
                DefaultRequestHeaders =
                {
                    {"User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36"}
                }
            };
        }

        protected async Task ProcessLinks<T>(DbSet<T> linkSet, string componentType) where T : Link
        {
            var links = linkSet.Where(l => l.IsActive).ToList();
            Console.WriteLine($"Found {links.Count} link(s)");

            foreach (var link in links)
            {
                try
                {
                    var response = await _httpClient.GetAsync(link.Url);
                    response.EnsureSuccessStatusCode();
                    var html = await response.Content.ReadAsStringAsync();

                    var doc = new HtmlDocument();
                    doc.LoadHtml(html);

                    var componentLinks = string.IsNullOrEmpty(link.Setting)
                        ? doc.DocumentNode.SelectNodes("//a[@class='product-link']") 
                        : doc.DocumentNode.SelectNodes(link.Setting);

                    if (componentLinks != null)    
                    {
                        var validLinks = componentLinks
                            .Select(a => a.GetAttributeValue("href", string.Empty))
                            .Where(href => !string.IsNullOrEmpty(href))
                            .ToList();

                        foreach (var componentLink in validLinks)
                        {
                            Console.WriteLine($"Found {componentType} link for {link.SiteName}: {componentLink}");
                        }
                    }
                    else
                    {
                        Console.WriteLine($"No links found for {link.Url} with selector: {link.Setting}");
                    }

                    await Task.Delay(new Random().Next(1000, 5000)); // Задержка 1-5 секунд
                }
                catch (HttpRequestException ex)
                {
                    Console.WriteLine($"Error scraping {link.Url}: {ex.Message} (Status: {ex.StatusCode})");
                }
            }
        }

        public void Dispose()
        {
            _httpClient.Dispose();
        }
    }
}