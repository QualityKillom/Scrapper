using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos;

namespace Infrastructure_Scrapper.Repositories;

public class RepositoryGPULink
{
    private readonly ServiceDbContext _context;
    
    public RepositoryGPULink(ServiceDbContext context)
    {
        _context = context;
    }
    public async Task<List<GPULinkDto>> GetGpuLinksAsync()
    {
        return await _context.GpuReferenceLinks
            .AsNoTracking()
            .Select(c => new GPULinkDto
            {
                SiteName = c.SiteName,
                Url = c.Url
            })
            .ToListAsync();
    }
}