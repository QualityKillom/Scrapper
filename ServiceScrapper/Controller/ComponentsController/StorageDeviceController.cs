using Infrastructure_Scrapper.DAL;

namespace ServiceScrapper.Controller.ComponentsController;

public class StorageDeviceController : BaseController
{
    public StorageDeviceController(ServiceDbContext context) : base(context)
    {
    }

    public async Task ScrapeLinks()
    {
        await ProcessLinks(_context.CaseReferenceLinks, "StorageDevice");
    }
}