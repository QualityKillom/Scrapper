using Infrastructure_Scrapper.DAL;

namespace ServiceScrapper.Controller.ComponentsController;

public class CPUController : BaseController
{
    public CPUController(ServiceDbContext context) : base(context)
    {
    }
    
    public async Task ScrapeLinks()
    {
        await ProcessLinks(_context.CaseReferenceLinks, "CPU");
    }
}