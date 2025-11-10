using Infrastructure_Scrapper.DAL;

namespace ServiceScrapper.Controller.ComponentsController;

public class PcCoolingController : BaseController
{
    public PcCoolingController(ServiceDbContext context) : base(context)
    {
    }

    public async Task ScrapeLinks()
    {
        await ProcessLinks(_context.CaseReferenceLinks, "PcCooling");
    }
}