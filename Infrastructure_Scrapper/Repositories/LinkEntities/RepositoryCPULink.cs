using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos;

namespace Infrastructure_Scrapper.Repositories.LinkEntities;

public class RepositoryCPULink
{
    private readonly ServiceDbContext _context;

    public RepositoryCPULink(ServiceDbContext context)
    {
        _context = context;
    }

    public async Task<List<CPULinkDto>> GetCpuLinksAsync()
    {
        return await _context.CpuReferenceLinks
            .AsNoTracking()
            .Select(c => new CPULinkDto
            {
                SiteName = c.SiteName,
                Url = c.Url
            })
            .ToListAsync();
    }
}