using Infrastructure_Scrapper.DAL;

namespace Infrastructure_Scrapper.Repositories;

public class RepositoryGPULink
{
    private readonly ServiceDbContext _context;
    
    public RepositoryGPULink(ServiceDbContext context)
    {
        _context = context;
    }
    public async Task<List<GPULink>> GetGpuLinksAsync()
    {
        return await _context.GpuReferenceLinks
            .AsNoTracking()
            .ToListAsync();
    }
}