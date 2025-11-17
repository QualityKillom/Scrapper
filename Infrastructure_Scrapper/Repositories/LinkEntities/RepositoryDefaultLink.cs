using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos;

namespace Infrastructure_Scrapper.Repositories;

public class RepositoryDefaultLink 
{
    private readonly ServiceDbContext _context;
    
    public RepositoryDefaultLink(ServiceDbContext context)
    {
        _context = context;
    }

    public async Task<List<DefaultLinkDto>> GetDefaultLinksAsync()
    {
        return await _context.DefaultReferenceLinks
            .AsNoTracking()
            .Select(c => new DefaultLinkDto
            {
                SiteName = c.SiteName,
                Url = c.Url
            })
            .ToListAsync();
    }
}