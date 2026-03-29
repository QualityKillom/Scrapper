using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure_Scrapper.DAL.ForumConfiguration;

public class ThreadConfiguration : IEntityTypeConfiguration<Domain.Entities.Forum.Thread>
{
    public void Configure(EntityTypeBuilder<Domain.Entities.Forum.Thread> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Title).HasMaxLength(300).IsRequired();
        b.Property(x => x.Content).HasMaxLength(10000).IsRequired();
        b.HasMany(x => x.Posts).WithOne(p => p.Thread).HasForeignKey(p => p.ThreadId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(x => x.Tags).WithOne(tt => tt.Thread).HasForeignKey(tt => tt.ThreadId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.CategoryId);
        b.HasIndex(x => x.AuthorId);
        b.HasIndex(x => x.CreatedAt);
    }
}
