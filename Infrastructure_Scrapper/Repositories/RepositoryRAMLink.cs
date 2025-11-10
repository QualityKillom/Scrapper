using Infrastructure_Scrapper.DAL;

namespace Infrastructure_Scrapper.Repositories;

public class RepositoryRAMLink
{
    private readonly ServiceDbContext _context;
    
    public RepositoryRAMLink(ServiceDbContext context)
    {
        _context = context;
    }
    public async Task<List<RAMLink>> GetRamLinksAsync()
    {
        return await _context.RamReferenceLinks
            .AsNoTracking()
            .ToListAsync();
    }
}