// Infrastructure_Scrapper/DAL/ServiceDbContext.cs

using Domain_Scrapper.ValueObject;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos;

namespace Infrastructure_Scrapper.DAL
{
    public class ServiceDbContext : DbContext
    {
       public DbSet<Link> Links { get; set; }
       public DbSet<Setting> Settings { get; set; }
       public DbSet<Shop> Shops { get; set; }
       public DbSet<Category> Categories { get; set; }
        public ServiceDbContext(DbContextOptions<ServiceDbContext> options)
            : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
           
        }
    }
}