using Domain_Scrapper.ValueObject;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure_Scrapper.DAL.LinkConfiguration;

public class SettingConfiguration : IEntityTypeConfiguration<Setting>
{
    public void Configure(EntityTypeBuilder<Setting> builder)
    {
        builder.ToTable("settings_for_scrapping_link")
            .HasKey(k => k.id);

        builder.Property(p => p.id)
            .HasColumnName("id");

        builder.Property(p => p.SiteName)
            .HasColumnName("site_name")
            .IsRequired();

        // КРИТИЧНО: правильно маппим Settings -> setting
        builder.Property(p => p.Settings)
            .HasColumnName("setting")
            .IsRequired();

        builder.Property(p => p.CreatedAt)
            .HasColumnName("created_at");

        builder.Property(p => p.UpdatedAt)
            .HasColumnName("updated_at");

        builder.Property(p => p.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true);

        builder.HasIndex(p => p.SiteName)
            .HasDatabaseName("idx_settings_for_scrapping_link_site_name")
            .IncludeProperties(p => new { p.id, p.Settings, p.IsActive });
    }
}