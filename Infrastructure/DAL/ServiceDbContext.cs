using Domain.Entities.ForLink;
namespace Infrastructure_Scrapper.DAL
{
    public class ServiceDbContext : DbContext
    {
       public DbSet<Link> Links { get; set; }
       public DbSet<Setting> Settings { get; set; }
       public DbSet<Shop> Shops { get; set; }
       public DbSet<Category> Categories { get; set; }
       public DbSet<Component> Components { get; set; }
       public DbSet<LinkType> LinkTypes { get; set; }

        public ServiceDbContext(DbContextOptions<ServiceDbContext> options)
            : base(options)
        {
        }

        // Infrastructure/DAL/ServiceDbContext.cs
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ServiceDbContext).Assembly);
        }
    }
}