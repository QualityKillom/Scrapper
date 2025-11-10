using Infrastructure_Scrapper.DAL;

namespace ServiceScrapper.Controller.ComponentsController;

public class RAMController : BaseController
{
    public RAMController(ServiceDbContext context) : base(context)
    {
    }

    public async Task ScrapeLinks()
    {
        await ProcessLinks(_context.CaseReferenceLinks, "RAM");
    }
}