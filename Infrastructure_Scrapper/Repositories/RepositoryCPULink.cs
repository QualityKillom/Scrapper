using Infrastructure_Scrapper.DAL;

namespace Infrastructure_Scrapper.Repositories;

public class RepositoryCPULink
{
    private readonly ServiceDbContext _context;

    public RepositoryCPULink(ServiceDbContext context)
    {
        _context = context;
    }

    public async Task<List<CPULink>> GetCpuLinksAsync()
    {
        return await _context.CpuReferenceLinks
            .AsNoTracking()
            .ToListAsync();
    }
}