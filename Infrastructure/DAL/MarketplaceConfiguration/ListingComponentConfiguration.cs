using Domain.Entities.Marketplace;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure_Scrapper.DAL.MarketplaceConfiguration;

public class ListingComponentConfiguration : IEntityTypeConfiguration<ListingComponent>
{
    public void Configure(EntityTypeBuilder<ListingComponent> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.CategoryName).HasMaxLength(100).IsRequired();
        b.Property(x => x.ComponentName).HasMaxLength(300).IsRequired();
        b.Property(x => x.ComponentUrl).HasMaxLength(500);
    }
}
