namespace Infrastructure_Scrapper.DAL.LinkEntitiesConfiguration;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> b)
    {
        b.ToTable("Category");

        b.HasKey(x => x.Id);

        b.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        b.Property(x => x.IsActive)
            .HasDefaultValue(false);

        b.Property(x => x.CreatedAt)
            .IsRequired();

        b.Property(x => x.UpdatedAt)
            .IsRequired();

        // Уникальная категория по имени
        b.HasIndex(x => x.Name)
            .IsUnique();

        // Category -> Setting (каждая категория привязана к одному паттерну)
        b.HasOne(c => c.Setting)
            .WithMany()
            .HasForeignKey(c => c.SettingId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}