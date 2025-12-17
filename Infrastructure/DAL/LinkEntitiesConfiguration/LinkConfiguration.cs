using Domain.Entities.ForLink;

namespace Infrastructure_Scrapper.DAL.LinkEntitiesConfiguration;

public class LinkConfiguration : IEntityTypeConfiguration<Link>
{
    public void Configure(EntityTypeBuilder<Link> b)
    {
        b.ToTable("Link");

        b.HasKey(x => x.Id);

        b.Property(x => x.Url)
            .IsRequired()
            .HasMaxLength(500);

        b.Property(x => x.CreatedAt)
            .IsRequired();

        b.Property(x => x.UpdatedAt)
            .IsRequired();

        b.Property(x => x.IsActive)
            .HasDefaultValue(false);
        // ✅ Shop
        b.HasOne(x => x.Shop)
            .WithMany(x => x.Links)
            .HasForeignKey(x => x.ShopId)
            .OnDelete(DeleteBehavior.Cascade);

        // ✅ Category
        b.HasOne(x => x.Category)
            .WithMany(x => x.Links) // ⚠ если Links есть
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // ✅ LinkType
        b.HasOne(x => x.LinkType)
            .WithMany(x => x.Links) // ⚠ если Links есть
            .HasForeignKey(x => x.LinkTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.ShopId, x.Url })
            .IsUnique();
    }
}