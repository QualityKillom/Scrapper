using Domain.Entities.ForLink;

namespace Infrastructure_Scrapper.DAL.LinkEntitiesConfiguration;

public class SettingConfiguration : IEntityTypeConfiguration<Setting>
{
    public void Configure(EntityTypeBuilder<Setting> b)
    {
        b.ToTable("Setting");

        b.HasKey(x => x.Id);

        b.Property(x => x.Pattern)
            .IsRequired()
            .HasMaxLength(500);

        b.Property(x => x.CreatedAt)
            .IsRequired();

        b.Property(x => x.UpdatedAt)
            .IsRequired();

        b.Property(x => x.IsActive)
            .HasDefaultValue(false);

        // Уникальный паттерн
        b.HasIndex(x => x.Pattern)
            .IsUnique();
        
        b.HasOne(s => s.Category)
            .WithMany(c => c.Settings)
            .HasForeignKey(s => s.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}