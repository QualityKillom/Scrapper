using Infrastructure_Scrapper.DAL;

namespace ServiceScrapper.Controller.ComponentsController;

public class MotherboardController : BaseController
{
    public MotherboardController(ServiceDbContext context) : base(context)
    {
    }

    public async Task ScrapeLinks()
    {
        await ProcessLinks(_context.CaseReferenceLinks, "Motherboard");
    }
}