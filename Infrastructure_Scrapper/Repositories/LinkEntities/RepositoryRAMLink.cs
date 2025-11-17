using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos;

namespace Infrastructure_Scrapper.Repositories;

public class RepositoryRAMLink
{
    private readonly ServiceDbContext _context;
    
    public RepositoryRAMLink(ServiceDbContext context)
    {
        _context = context;
    }
    public async Task<List<RAMLinkDto>> GetRamLinksAsync()
    {
        return await _context.RamReferenceLinks
            .AsNoTracking()
            .Select(c => new RAMLinkDto
            {
                SiteName = c.SiteName,
                Url = c.Url
            })
            .ToListAsync();
    }
}