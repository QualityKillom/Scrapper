namespace Infrastructure_Scrapper.DAL.LinkEntitiesConfiguration;

public class ComponentConfiguration : IEntityTypeConfiguration<Component>
{
    public void Configure(EntityTypeBuilder<Component> b)
    {
        b.ToTable("Component");

        b.HasKey(x => x.Id);

        b.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(500);

        b.Property(x => x.Url)
            .HasMaxLength(2000);

        b.Property(x => x.Price)
            .HasPrecision(12, 2);

        b.Property(x => x.ImageUrl)
            .HasMaxLength(2000);

        b.Property(x => x.SpecsJson)
            .HasColumnType("text")
            .HasDefaultValue("{}");

        b.Property(x => x.CreatedAt)
            .IsRequired();

        b.Property(x => x.UpdatedAt)
            .IsRequired();

        b.Property(x => x.IsActive)
            .HasDefaultValue(false);

        // ✅ Shop
        b.HasOne(x => x.Shop)
            .WithMany(x => x.Components)
            .HasForeignKey(x => x.ShopId)
            .OnDelete(DeleteBehavior.Cascade);

        // ✅ Category
        b.HasOne(x => x.Category)
            .WithMany(x => x.Components) // ⚠ если Links есть
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // ✅ LinkType
        b.HasOne(x => x.LinkType)
            .WithMany(x => x.Components) // ⚠ если Links есть
            .HasForeignKey(x => x.LinkTypeId)
            .OnDelete(DeleteBehavior.Restrict);
        
        b.HasIndex(x => x.Url)
            .IsUnique()
            .HasFilter("\"Url\" IS NOT NULL");
    }
}