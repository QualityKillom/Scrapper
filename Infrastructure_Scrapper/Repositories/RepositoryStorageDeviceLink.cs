using Infrastructure_Scrapper.DAL;

namespace Infrastructure_Scrapper.Repositories;

public class RepositoryStorageDeviceLink
{
    private readonly ServiceDbContext _context;
    
    public RepositoryStorageDeviceLink(ServiceDbContext context)
    {
        _context = context;
    }
    public async Task<List<StorageDeviceLink>> GetStorageDeviceLinksAsync()
    {
        return await _context.StorageDeviceReferenceLinks
            .AsNoTracking()
            .ToListAsync();
    }
}