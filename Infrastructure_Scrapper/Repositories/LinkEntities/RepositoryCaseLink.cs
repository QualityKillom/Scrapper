using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos;

namespace Infrastructure_Scrapper.Repositories;

public class RepositoryCaseLink
{
    private readonly ServiceDbContext _context;

    public RepositoryCaseLink(ServiceDbContext context)
    {
        _context = context;
    }

    public async Task<List<CaseLinkDto>> GetCaseLinksAsync()
    {
        return await _context.CaseReferenceLinks
            .AsNoTracking()
            .Select(c => new CaseLinkDto
            {
                SiteName = c.SiteName,
                Url = c.Url
            })
            .ToListAsync();
    }
}