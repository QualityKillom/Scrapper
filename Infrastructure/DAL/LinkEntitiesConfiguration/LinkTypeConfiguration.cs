using Domain.Entities.ForLink;

namespace Infrastructure_Scrapper.DAL.LinkEntitiesConfiguration;

public class LinkTypeConfiguration : IEntityTypeConfiguration<LinkType>
{
    public void Configure(EntityTypeBuilder<LinkType> b)
    {
        b.ToTable("LinkType");

        b.HasKey(x => x.Id);

        b.Property(x => x.Type)
            .IsRequired()
            .HasMaxLength(200);
        
        b.Property(x => x.IsActive)
            .HasDefaultValue(false);
        
        b.Property(x => x.CreatedAt)
            .IsRequired();

        b.Property(x => x.UpdatedAt)
            .IsRequired();

        // Уникальная категория по имени
        b.HasIndex(x => x.Type)
            .IsUnique();
    }
}