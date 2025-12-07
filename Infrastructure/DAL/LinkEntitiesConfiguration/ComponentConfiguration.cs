using Domain.Entities.ForLink;

namespace Infrastructure_Scrapper.DAL.LinkEntitiesConfiguration;

public class ComponentConfiguration : IEntityTypeConfiguration<Component>
{
    public void Configure(EntityTypeBuilder<Component> b)
    {
        b.ToTable("Component");

        b.HasKey(x => x.Id);

        b.Property(x => x.Name)
            .IsRequired()
            .HasMaxLength(200);

        b.Property(x => x.CreatedAt)
            .IsRequired();

        b.Property(x => x.UpdatedAt)
            .IsRequired();

        b.Property(x => x.IsActive)
            .HasDefaultValue(false);

        // FK: Shop — Components
        b.HasOne<Shop>()
            .WithMany(x => x.Components)
            .HasForeignKey(x => x.ShopId)
            .OnDelete(DeleteBehavior.Cascade);

        // FK: Category — Components
        b.HasOne<Category>()
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
        
        // FK: LinkType — Links
        b.HasOne<LinkType>()
            .WithMany()
            .HasForeignKey(x => x.LinkTypeId)
            .OnDelete(DeleteBehavior.Restrict);
        
        // Уникальность компонента в рамках магазина
        b.HasIndex(x => new { x.ShopId, x.Name })
            .IsUnique();
    }
}