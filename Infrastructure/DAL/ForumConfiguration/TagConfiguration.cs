using Domain.Entities.Forum;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure_Scrapper.DAL.ForumConfiguration;

public class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    public void Configure(EntityTypeBuilder<Tag> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(50).IsRequired();
        b.Property(x => x.Color).HasMaxLength(20);
        b.HasIndex(x => x.Name).IsUnique();
        b.HasMany(x => x.Threads).WithOne(tt => tt.Tag).HasForeignKey(tt => tt.TagId).OnDelete(DeleteBehavior.Cascade);
    }
}
