using System.Text.RegularExpressions;
using Domain.Entities.ForLink;
using Infrastructure_Scrapper.DAL;
using Microsoft.EntityFrameworkCore;

namespace ServiceScrapper.Controller
{
    public class ParsingService
    {
        private readonly ServiceDbContext _context;
        private readonly HttpClient _httpClient;
        private readonly ILogger<ParsingService> _logger;

        public ParsingService(ServiceDbContext context, IHttpClientFactory httpClientFactory, ILogger<ParsingService> logger)
        {
            _context = context;
            _httpClient = httpClientFactory.CreateClient();  // Используйте IHttpClientFactory для лучшей производительности
            _logger = logger;
        }

        /// <summary>
        /// Основной метод: Парсит все ссылки с типом "парсинг" и сохраняет компоненты.
        /// </summary>
        public async Task ParseAndSaveComponentsAsync()
        {
            // Шаг 1: Получить все активные ссылки с типом "парсинг"
            var parsingLinks = await _context.Set<Link>()
                .Include(l => l.Shop).ThenInclude(s => s.Setting)  // Включаем Shop и его Setting (Pattern)
                .Include(l => l.Category)
                .Include(l => l.LinkType)
                .Where(l => l.LinkType.Type == "парсинг" && l.IsActive)  // Только тип "парсинг" и активные
                .ToListAsync();

            if (!parsingLinks.Any())
            {
                _logger.LogInformation("Нет ссылок для парсинга.");
                return;
            }

            // Найти или создать LinkType для компонентов (вне цикла, чтобы избежать дубликатов)
            var componentLinkType = await _context.Set<LinkType>()
                .FirstOrDefaultAsync(lt => lt.Type == "компонент");

            if (componentLinkType == null)
            {
                componentLinkType = new LinkType("компонент");
                _context.Set<LinkType>().Add(componentLinkType);
                await _context.SaveChangesAsync();
            }

            var componentLinkTypeId = componentLinkType.Id;

            foreach (var link in parsingLinks)
            {
                try
                {
                    // Шаг 2: Проверить паттерн магазина
                    var pattern = link.Shop?.Setting?.Pattern;
                    if (string.IsNullOrWhiteSpace(pattern))
                    {
                        _logger.LogWarning($"Нет паттерна для магазина {link.Shop?.Name}. Пропуск ссылки {link.Url}.");
                        continue;
                    }

                    // Шаг 3: Скачать содержимое страницы
                    var response = await _httpClient.GetAsync(link.Url);
                    response.EnsureSuccessStatusCode();
                    var htmlContent = await response.Content.ReadAsStringAsync();

                    // Шаг 4: Применить regex для извлечения URL
                    var regex = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.Multiline);
                    var matches = regex.Matches(htmlContent);

                    var extractedUrls = new List<string>();
                    foreach (Match match in matches)
                    {
                        if (match.Groups.Count > 1)  // Предполагаем, что группа 1 — это URL
                        {
                            var relativeUrl = match.Groups[1].Value;
                            var fullUrl = MakeFullUrl(link.Shop.Domain, relativeUrl);
                            extractedUrls.Add(fullUrl);
                        }
                    }

                    // Шаг 5: Создать и сохранить Component для каждого URL (избегать дубликатов)
                    foreach (var url in extractedUrls.Distinct())  // Убираем дубликаты
                    {
                        // Проверяем, существует ли уже такой Component
                        var existingComponent = await _context.Set<Component>()
                            .FirstOrDefaultAsync(c => c.Url == url);

                        if (existingComponent != null)
                        {
                            _logger.LogInformation($"Компонент с URL {url} уже существует. Пропуск.");
                            continue;
                        }

                        // Placeholder для name, так как он не парсится из regex; можно улучшить, если regex захватывает имя (match.Groups[2])
                        var name = "Parsed Component from " + url;  // Или извлеките из URL, напр. System.IO.Path.GetFileName(url)

                        // Создаем новый Component с использованием конструктора
                        var component = new Component(
                            link.Shop.Id,
                            link.Category.Id,
                            componentLinkTypeId,
                            url,
                            name
                        );

                        _context.Set<Component>().Add(component);
                    }

                    await _context.SaveChangesAsync();
                    _logger.LogInformation($"Успешно спарсено {extractedUrls.Count} компонентов для ссылки {link.Url}.");
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Ошибка при парсинге ссылки {link.Url}.");
                }
            }
        }

        /// <summary>
        /// Делает полный URL из относительного, добавляя домен.
        /// </summary>
        private string MakeFullUrl(string domain, string relativeUrl)
        {
            if (relativeUrl.StartsWith("http"))
                return relativeUrl;  // Уже полный

            var baseUrl = $"https://{domain.TrimEnd('/')}";
            return $"{baseUrl}{relativeUrl}";
        }
    }
}