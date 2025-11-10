using Infrastructure_Scrapper.DAL;

namespace Infrastructure_Scrapper.Repositories;

public class RepositoryMotherboardLink
{
    private readonly ServiceDbContext _context;
    
    public RepositoryMotherboardLink(ServiceDbContext context)
    {
        _context = context;
    }
    public async Task<List<MotherboardLink>> GetMotherboardLinksAsync()
    {
        return await _context.MotherboardReferenceLinks
            .AsNoTracking()
            .ToListAsync();
    }
}