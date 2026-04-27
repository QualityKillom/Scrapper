using Domain.Entities.Forum;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure_Scrapper.DAL.ForumConfiguration;

public class PostConfiguration : IEntityTypeConfiguration<Post>
{
    public void Configure(EntityTypeBuilder<Post> b)
    {
        b.HasKey(x => x.Id);
        b.Property(x => x.Content).HasMaxLength(10000).IsRequired();
        b.HasMany(x => x.Likes).WithOne(l => l.Post).HasForeignKey(l => l.PostId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.ThreadId);
        b.HasIndex(x => x.AuthorId);
    }
}
