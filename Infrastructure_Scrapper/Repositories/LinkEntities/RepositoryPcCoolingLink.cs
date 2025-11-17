using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos;

namespace Infrastructure_Scrapper.Repositories;

public class RepositoryPcCoolingLink
{
    private readonly ServiceDbContext _context;
    
    public RepositoryPcCoolingLink(ServiceDbContext context)
    {
        _context = context;
    }
    public async Task<List<PcCoolingLinkDto>> GetPcCoolingSystemLinksAsync()
    {
        return await _context.PcCoolingSystemReferenceLinks
            .AsNoTracking()
            .Select(c => new PcCoolingLinkDto
            {
                SiteName = c.SiteName,
                Url = c.Url
            })
            .ToListAsync();
    }
}