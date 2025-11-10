using Infrastructure_Scrapper.DAL;

namespace Infrastructure_Scrapper.Repositories;

public class RepositoryCaseLink
{
    private readonly ServiceDbContext _context;

    public RepositoryCaseLink(ServiceDbContext context)
    {
        _context = context;
    }

    public async Task<List<CaseLink>> GetCaseLinksAsync()
    {
        return await _context.CaseReferenceLinks
            .AsNoTracking()
            .ToListAsync();
    }
}