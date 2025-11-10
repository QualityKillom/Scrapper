using Infrastructure_Scrapper.DAL;

namespace Infrastructure_Scrapper.Repositories;

public class RepositoryDefaultLink 
{
    private readonly ServiceDbContext _context;
    
    public RepositoryDefaultLink(ServiceDbContext context)
    {
        _context = context;
    }

    public async Task<List<DefaultLink>> GetDefaultLinksAsync()
    {
        return await _context.DefaultReferenceLinks
            .AsNoTracking()
            .ToListAsync();
    }
}