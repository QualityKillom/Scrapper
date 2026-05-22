using Domain.Entities.Forum;
using Domain.Entities.ForSupport;
using Domain.Entities.Marketplace;

namespace Infrastructure_Scrapper.DAL
{
    public class ServiceDbContext : DbContext
    {
        // Scraper
        public DbSet<Link> Links { get; set; }
        public DbSet<Setting> Settings { get; set; }
        public DbSet<Shop> Shops { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Component> Components { get; set; }
        public DbSet<LinkType> LinkTypes { get; set; }
        public DbSet<ScrapingStashEntry> ScrapingStash { get; set; }

        // Forum
        public DbSet<ForumCategory> ForumCategories { get; set; }
        public DbSet<Domain.Entities.Forum.Thread> Threads { get; set; }
        public DbSet<Post> Posts { get; set; }
        public DbSet<PostLike> PostLikes { get; set; }
        public DbSet<Tag> Tags { get; set; }
        public DbSet<ThreadTag> ThreadTags { get; set; }

        // Marketplace
        public DbSet<PcListing> PcListings { get; set; }
        public DbSet<ListingComponent> ListingComponents { get; set; }

        // Support
        public DbSet<SupportTicket> SupportTickets { get; set; }
        public DbSet<SupportMessage> SupportMessages { get; set; }

        public ServiceDbContext(DbContextOptions<ServiceDbContext> options) : base(options) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(ServiceDbContext).Assembly);
        }
    }
}
