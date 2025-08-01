namespace Infrastructure.Repositories;

public class RepositoryPSULink
{
    private readonly ServiceDbContext _context;
    
    public RepositoryPSULink(ServiceDbContext context)
    {
        _context = context;
    }
    public async Task<List<PSULink>> GetPsuLinksAsync()
    {
        return await _context.PsuReferenceLinks
            .AsNoTracking()
            .ToListAsync();
    }
}