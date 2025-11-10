using Infrastructure_Scrapper.DAL;

namespace ServiceScrapper.Controller.ComponentsController
{
    public class CaseController : BaseController
    {
        public CaseController(ServiceDbContext context) : base(context)
        {
        }

        public async Task ScrapeLinks()
        {
            await ProcessLinks(_context.CaseReferenceLinks, "Case");
        }
    }
}