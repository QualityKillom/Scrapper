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
            .WithMany(x => x.Shops)
            .HasForeignKey(s => s.SettingId)
            .IsRequired(false)  // Делает FK опциональным
            .OnDelete(DeleteBehavior.SetNull);  // Изменено на SetNull для избежания каскадного удаления,
    }
}