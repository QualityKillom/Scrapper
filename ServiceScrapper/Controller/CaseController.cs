using Domain.Entities;
using Domain.LinkEntities;
using Infrastructure.DAL;
using Infrastructure.Repositories;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ServiceScrapper.Controller;

public class CaseController : RepositoryCaseLink, IHostedService
{
    private readonly ILogger<CaseController> _logger;
    private readonly ServiceDbContext _context;

    public CaseController(ServiceDbContext context, ILogger<CaseController> logger) : base(context)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<Case>> ScrapeCase()
    {
        List<CaseLink> caseLinks = await GetCaseLinksAsync();
        var cases = new List<Case>();
        var processedUrls = new HashSet<string>();

        try
        {
            // Настройка Selenium
            var options = new ChromeOptions();
            // Не включаем --headless, чтобы браузер был видимым
            options.AddArgument("--user-agent=Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/129.0.0.0 Safari/537.36");
            options.AddArgument("--disable-blink-features=AutomationControlled");
            using var driver = new ChromeDriver(options);
            driver.Manage().Timeouts().PageLoad = TimeSpan.FromSeconds(30);

            foreach (var caseLink in caseLinks)
            {
                // Проверяем, не обработан ли URL ранее
                if (!processedUrls.Add(caseLink.Url))
                {
                    _logger.LogInformation($"URL {caseLink.Url} уже обработан, пропускаем.");
                    continue;
                }

                try
                {
                    // Загружаем страницу
                    _logger.LogInformation($"Открываем страницу: {caseLink.Url}");
                    driver.Navigate().GoToUrl(caseLink.Url);

                    // Ждём ввода данных пользователем
                    Console.WriteLine($"Страница {caseLink.Url} открыта. Введите данные для скрейпинга:");
                    Console.WriteLine("Введите заголовок (или оставьте пустым для использования driver.Title):");
                    string title = Console.ReadLine();
                    if (string.IsNullOrWhiteSpace(title))
                    {
                        title = driver.Title; // Используем заголовок страницы, если ничего не введено
                    }

                    Console.WriteLine("Введите содержимое (или нажмите Enter для пропуска):");
                    string content = Console.ReadLine();

                    // Создаём объект Case
                    var caseData = new Case
                    {
                    };

                    // Сохраняем в список и в БД
                    cases.Add(caseData);
                    await _context.SaveChangesAsync();
                    _logger.LogInformation($"Данные для {caseLink.Url} успешно сохранены.");

                    // Закрываем текущую страницу (вкладку не закрываем, просто очищаем)
                    driver.Navigate().GoToUrl("about:blank"); // Очищаем браузер перед следующей ссылкой
                }
                catch (WebDriverException ex)
                {
                    _logger.LogWarning($"Ошибка при загрузке {caseLink.Url}: {ex.Message}");
                    Console.WriteLine($"Ошибка при загрузке страницы. Перейти к следующей? (y/n)");
                    if (Console.ReadLine().ToLower() != "y")
                    {
                        break; // Прерываем цикл, если пользователь не хочет продолжать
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
        finally
        {
         
        }
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Запуск сервиса скрейпинга...");
        // Запускаем ScrapeCase один раз при старте сервиса
        Task.Run(async () => await ScrapeCase(), cancellationToken);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Остановка сервиса скрейпинга...");
        return Task.CompletedTask;
    }
}