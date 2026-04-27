using Domain.Entities.ForSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure_Scrapper.DAL.SupportConfiguration;

public class SupportMessageConfiguration : IEntityTypeConfiguration<SupportMessage>
{
    public void Configure(EntityTypeBuilder<SupportMessage> b)
    {
        b.ToTable("SupportMessage");
        b.HasKey(x => x.Id);

        b.Property(x => x.Text).HasMaxLength(5000).IsRequired();

        b.HasIndex(x => x.TicketId);
        b.HasIndex(x => x.SenderId);
        b.HasIndex(x => x.CreatedAt);
    }
}
