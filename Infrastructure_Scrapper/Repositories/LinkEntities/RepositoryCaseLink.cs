using AutoMapper;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos;

namespace Infrastructure_Scrapper.Repositories.LinkEntities
{
    public class RepositoryCaseLink
    {
        private readonly ServiceDbContext _context;
        private readonly IMapper _mapper;

        public RepositoryCaseLink(ServiceDbContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<List<CaseLinkDto>> GetCaseLinksAsync()
        {
            var caseLinks = await _context.CaseReferenceLinks
                .AsNoTracking()
                .ToListAsync();

            return _mapper.Map<List<CaseLinkDto>>(caseLinks);
        }
    }
}