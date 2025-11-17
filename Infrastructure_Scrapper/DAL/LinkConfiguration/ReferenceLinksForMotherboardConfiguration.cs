
namespace Infrastructure_Scrapper.DAL.LinkConfiguration
{
    public class ReferenceLinksForMotherboardConfiguration : IEntityTypeConfiguration<MotherboardLink>
    {
        public void Configure(EntityTypeBuilder<MotherboardLink> builder)
        {
            builder.ToTable("reference_links_for_motherboard")
                .HasKey(k => k.id);

            builder.Property(p => p.SiteName)
                .HasColumnName("site_name")
                .HasMaxLength(255)
                .IsRequired();

            builder.Property(p => p.Url)
                   .HasColumnName("url")
                   .IsRequired();

            builder.Property(p => p.CreatedAt)
                .HasColumnName("created_at");

            builder.Property(p => p.UpdatedAt)
                .HasColumnName("updated_at");

            builder.Property(p => p.IsActive)
                .HasColumnName("is_active")
                .HasDefaultValue(false);
            
            builder.HasIndex(p => p.IsActive)
                .HasDatabaseName("idx_reference_links_motherboard_is_active")
                .IncludeProperties(p => new { p.id, p.SiteName, p.Url });
        }
    }
}