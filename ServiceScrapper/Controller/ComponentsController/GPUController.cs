using Infrastructure_Scrapper.DAL;

namespace ServiceScrapper.Controller.ComponentsController
{
    public class GPUController : BaseController
    {
        public GPUController(ServiceDbContext context) : base(context)
        {
        }

        public async Task ScrapeLinks()
        {
            await ProcessLinks(_context.GpuReferenceLinks, "GPU");
        }
    }
}