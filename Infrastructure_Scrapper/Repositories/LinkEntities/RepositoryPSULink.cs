using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos;

namespace Infrastructure_Scrapper.Repositories;

public class RepositoryPSULink
{
    private readonly ServiceDbContext _context;
    
    public RepositoryPSULink(ServiceDbContext context)
    {
        _context = context;
    }
    public async Task<List<PSULinkDto>> GetPsuLinksAsync()
    {
        return await _context.PsuReferenceLinks
            .AsNoTracking()
            .Select(c => new PSULinkDto
            {
                SiteName = c.SiteName,
                Url = c.Url
            })
            .ToListAsync();
    }
}