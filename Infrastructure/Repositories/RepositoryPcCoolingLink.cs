namespace Infrastructure.Repositories;

public class RepositoryPcCoolingLink
{
    private readonly ServiceDbContext _context;
    
    public RepositoryPcCoolingLink(ServiceDbContext context)
    {
        _context = context;
    }
    public async Task<List<PcCoolingLink>> GetPcCoolingSystemLinksAsync()
    {
        return await _context.PcCoolingSystemReferenceLinks
            .AsNoTracking()
            .ToListAsync();
    }
}