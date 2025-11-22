using Infrastructure_Scrapper.DAL;

namespace ServiceScrapper.Controller.ComponentsController;

public class  PSUController: BaseController
{
    public PSUController(ServiceDbContext context) : base(context)
    {
    }

    public async Task ScrapeLinks()
    {
        await ProcessLinks(_context.CaseReferenceLinks, "PSU");
    }
}