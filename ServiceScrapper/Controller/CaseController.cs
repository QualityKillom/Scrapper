using Domain.Entities;
using Domain.LinkEntities;
using Infrastructure.DAL;
using Infrastructure.Repositories;
using Microsoft.Extensions.DependencyInjection;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;

namespace ServiceScrapper.Controller;

public class CaseController : RepositoryCaseLink, IHostedService
{
    private readonly ILogger<CaseController> _logger;
    private readonly IServiceScopeFactory _scopeFactory;

    public CaseController(IServiceScopeFactory scopeFactory, ILogger<CaseController> logger) : base(null)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task<List<Case>> ScrapeCase()
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ServiceDbContext>();
        var repository = new RepositoryCaseLink(context); // Создаём временный репозиторий с контекстом
        List<CaseLink> caseLinks = await repository.GetCaseLinksAsync();
        var cases = new List<Case>();
        var processedUrls = new HashSet<string>();

        try
        {
            var options = new ChromeOptions();
            options.AddArgument("--user-agent=Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/129.0.0.0 Safari/537.36");
            options.AddArgument("--disable-blink-features=AutomationControlled");
            using var driver = new ChromeDriver(options);
            driver.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(30);

            foreach (var caseLink in caseLinks)
            {
                if (!processedUrls.Add(caseLink.Url))
                {
                    _logger.LogInformation($"URL {caseLink.Url} уже обработан, пропускаем.");
                    continue;
                }

                try
                {
                    _logger.LogInformation($"Открываем страницу: {caseLink.Url}");
                    driver.Navigate().GoToUrl(caseLink.Url);

                    Console.WriteLine($"Страница {caseLink.Url} открыта. Введите данные для скрейпинга:");
                    Console.WriteLine("Введите заголовок (или оставьте пустым для использования driver.Title):");
                    string title = Console.ReadLine();
                    if (string.IsNullOrWhiteSpace(title))
                    {
                        title = driver.Title;
                    }

                    Console.WriteLine("Введите содержимое (или нажмите Enter для пропуска):");
                    string content = Console.ReadLine();

                    var caseData = new Case
                    {
                        // Заполните свойства caseData
                    };

                    cases.Add(caseData);
                    await context.SaveChangesAsync();
                    _logger.LogInformation($"Данные для {caseLink.Url} успешно сохранены.");

                    driver.Navigate().GoToUrl("about:blank");
                }
                catch (WebDriverException ex)
                {
                    _logger.LogWarning($"Ошибка при загрузке {caseLink.Url}: {ex.Message}");
                    Console.WriteLine($"Ошибка при загрузке страницы. Перейти к следующей? (y/n)");
                    if (Console.ReadLine().ToLower() != "y")
                    {
                        break;
                    }
                }
            }

            _logger.LogInformation($"Скрейпинг завершён, обработано {cases.Count} страниц.");
            return cases;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Общая ошибка при скрейпинге: {ex.Message}");
            return cases;
        }
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Запуск сервиса скрейпинга...");
        Task.Run(async () => await ScrapeCase(), cancellationToken);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Остановка сервиса скрейпинга...");
        return Task.CompletedTask;
    }
}