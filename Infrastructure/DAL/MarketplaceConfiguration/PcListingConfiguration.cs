using Domain.Entities.Marketplace;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure_Scrapper.DAL.MarketplaceConfiguration;

public class PcListingConfiguration : IEntityTypeConfiguration<PcListing>
{
    public void Configure(EntityTypeBuilder<PcListing> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Title).HasMaxLength(200).IsRequired();
        b.Property(x => x.Description).HasMaxLength(5000);
        b.Property(x => x.Price).HasColumnType("decimal(12,2)");
        b.Property(x => x.Condition).HasMaxLength(20);
        b.Property(x => x.ContactPhone).HasMaxLength(30);
        b.Property(x => x.ContactCity).HasMaxLength(100);
        b.Property(x => x.ImageUrl).HasMaxLength(500);
        b.Property(x => x.Status).HasConversion<string>();
        b.HasMany(x => x.Components).WithOne(c => c.Listing).HasForeignKey(c => c.ListingId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.SellerId);
        b.HasIndex(x => x.Status);
        b.HasIndex(x => x.CreatedAt);
    }
}
