using Domain.Entities.ForLink;

namespace Infrastructure_Scrapper.DAL.LinkEntitiesConfiguration;

public class ShopConfigurationonfiguration : IEntityTypeConfiguration<Shop>
{
    public void Configure(EntityTypeBuilder<Shop> b)
    {
        b.ToTable("Shop");

        b.HasKey(x => x.Id);

        b.Property(x => x.Name)
            .IsRequired();

        b.Property(x => x.Domain)
            .IsRequired();

        b.Property(x => x.IsActive)
            .HasDefaultValue(false);
        
        b.Property(x => x.CreatedAt)
            .IsRequired();

        b.Property(x => x.UpdatedAt)
            .IsRequired();  

       
        b.HasOne(s => s.Setting)
            .WithOne(x => x.Shop)
            .HasForeignKey<Setting>(x => x.ShopId)
            .IsRequired(false)  // Делает FK опциональным
            .OnDelete(DeleteBehavior.Cascade);  // Или измените на Restrict/SetNull, если нужно
    }
}