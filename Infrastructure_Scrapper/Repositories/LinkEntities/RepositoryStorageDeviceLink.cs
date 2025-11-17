using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos;

namespace Infrastructure_Scrapper.Repositories;

public class RepositoryStorageDeviceLink
{
    private readonly ServiceDbContext _context;
    
    public RepositoryStorageDeviceLink(ServiceDbContext context)
    {
        _context = context;
    }
    public async Task<List<StorageDeviceLinkDto>> GetStorageDeviceLinksAsync()
    {
        return await _context.StorageDeviceReferenceLinks
            .AsNoTracking()
            .Select(c => new StorageDeviceLinkDto
            {
                SiteName = c.SiteName,
                Url = c.Url
            })
            .ToListAsync();
    }
}