
namespace Infrastructure_Scrapper.DAL.LinkConfiguration
{
    public class DefaultReferenceLinkConfiguration : IEntityTypeConfiguration<DefaultLink>
    {
        public void Configure(EntityTypeBuilder<DefaultLink> builder)
        {
            builder.ToTable("default_reference_links")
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
                .HasDatabaseName("idx_default_reference_links_is_active")
                .IncludeProperties(p => new { p.id, p.SiteName, p.Url });
        }
    }
}