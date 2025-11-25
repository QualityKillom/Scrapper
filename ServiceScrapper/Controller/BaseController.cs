using Domain_Scrapper.LinkEntities;
using Domain_Scrapper.ValueObject;
using HtmlAgilityPack;
using Infrastructure_Scrapper.DAL;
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
            Console.WriteLine($"Found {links.Count} link(s) {componentType}");
        }

        public void Dispose()
        {
            _httpClient.Dispose();
        }
    }
}