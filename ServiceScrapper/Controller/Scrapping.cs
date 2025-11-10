using Infrastructure_Scrapper.DAL;
using ServiceScrapper.Controller.ComponentsController;

namespace ServiceScrapper.Controller
{
    public class Scrapping : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;

        public Scrapping(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var context = scope.ServiceProvider.GetRequiredService<ServiceDbContext>();

                        // Создание и вызов контроллеров для каждого компонента
                        var caseController = new CaseController(context);
                        var gpuController = new GPUController(context);
                        var cpuController = new CPUController(context);
                        var motherboardController = new MotherboardController(context);
                        var pcCoolingController = new PcCoolingController(context);
                        var psuController = new PSUController(context);
                        var ramController = new RAMController(context);
                        var storageController = new StorageDeviceController(context);

                        // Вызов методов парсинга
                        await caseController.ScrapeLinks();
                        await gpuController.ScrapeLinks();
                        await cpuController.ScrapeLinks();
                        await motherboardController.ScrapeLinks();
                        await pcCoolingController.ScrapeLinks();
                        await psuController.ScrapeLinks();
                        await ramController.ScrapeLinks();
                        await storageController.ScrapeLinks();

                        // Очистка ресурсов
                        caseController.Dispose();
                        gpuController.Dispose();
                        cpuController.Dispose();
                        motherboardController.Dispose();
                        pcCoolingController.Dispose();
                        psuController.Dispose();
                        ramController.Dispose();
                        storageController.Dispose();
                    }

                    // Интервал между циклами (например, 5 минут)
                    await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error during scraping: {ex.Message}");
                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); // Пауза при ошибке
                }
            }
        }
    }
}