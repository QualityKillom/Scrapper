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
        // FK: Shop — Links
        b.HasOne<Shop>()
            .WithMany(x => x.Links)
            .HasForeignKey(x => x.ShopId)
            .OnDelete(DeleteBehavior.Cascade);

        // FK: Category — Links
        b.HasOne<Category>()
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
        
        // FK: LinkType — Links
        b.HasOne<LinkType>()
            .WithMany()
            .HasForeignKey(x => x.LinkTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        // Уникальность: один и тот же URL не может быть у одного магазина
        b.HasIndex(x => new { x.ShopId, x.Url })
            .IsUnique();
    }
}