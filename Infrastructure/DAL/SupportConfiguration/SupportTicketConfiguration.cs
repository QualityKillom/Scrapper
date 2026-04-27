using Domain.Entities.ForSupport;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure_Scrapper.DAL.SupportConfiguration;

public class SupportTicketConfiguration : IEntityTypeConfiguration<SupportTicket>
{
    public void Configure(EntityTypeBuilder<SupportTicket> b)
    {
        b.ToTable("SupportTicket");
        b.HasKey(x => x.Id);

        b.Property(x => x.Subject).HasMaxLength(300).IsRequired();
        b.Property(x => x.Status).HasConversion<int>();

        b.HasMany(x => x.Messages)
            .WithOne(m => m.Ticket!)
            .HasForeignKey(m => m.TicketId)
            .OnDelete(DeleteBehavior.Cascade);

        b.HasIndex(x => x.UserId);
        b.HasIndex(x => x.AssignedStaffId);
        b.HasIndex(x => x.Status);
        b.HasIndex(x => x.CreatedAt);
    }
}
