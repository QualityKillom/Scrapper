using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos;

namespace Infrastructure_Scrapper.Repositories;

public class RepositoryMotherboardLink
{
    private readonly ServiceDbContext _context;
    
    public RepositoryMotherboardLink(ServiceDbContext context)
    {
        _context = context;
    }
    public async Task<List<MotherboardLinkDto>> GetMotherboardLinksAsync()
    {
        return await _context.MotherboardReferenceLinks
            .AsNoTracking()
            .Select(c => new MotherboardLinkDto
            {
                SiteName = c.SiteName,
                Url = c.Url
            })
            .ToListAsync();
    }
}