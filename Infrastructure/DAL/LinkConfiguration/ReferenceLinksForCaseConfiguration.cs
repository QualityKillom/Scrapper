namespace Infrastructure.DAL.LinkConfiguration
{
    public class ReferenceLinksForCaseConfiguration : IEntityTypeConfiguration<CaseLink>
    {
        public void Configure(EntityTypeBuilder<CaseLink> builder)
        {
            builder.ToTable("reference_links_for_case")
                .HasKey(k => k.id);

            builder.Property(p => p.SiteName)
                .HasColumnName("site_name")
                .IsRequired();

            builder.Property(p => p.Url) // Настройка Url как string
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
                .HasDatabaseName("idx_reference_links_case_is_active")
                .IncludeProperties(p => new { p.id, p.SiteName, p.Url });
        }
    }
}