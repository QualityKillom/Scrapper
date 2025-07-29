using Microsoft.EntityFrameworkCore;

namespace Infrastructure.DAL;

public class ServiceDbContext : DbContext
{
    public ServiceDbContext(DbContextOptions<ServiceDbContext> options)
        : base(options)
    {
    }
    
    
}
