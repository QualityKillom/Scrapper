using Domain.Entities.Builds;
using Domain.Entities.Games;
using Domain.Entities.Messenger;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Web.Identity.Entities;

namespace Web.DAL;

public class WebDbContext : IdentityDbContext<WebUser, IdentityRole<Guid>, Guid>
{
    public WebDbContext(DbContextOptions<WebDbContext> options)
        : base(options)
    {
    }

    // ── Builds ─────────────────────────────────────────────────────
    public DbSet<PublishedBuild> PublishedBuilds => Set<PublishedBuild>();
    public DbSet<BuildLike>      BuildLikes      => Set<BuildLike>();
    public DbSet<BuildComment>   BuildComments   => Set<BuildComment>();

    // ── Messenger ──────────────────────────────────────────────────
    public DbSet<Conversation>  Conversations  => Set<Conversation>();
    public DbSet<DirectMessage> DirectMessages => Set<DirectMessage>();

    // ── Games ──────────────────────────────────────────────────────
    public DbSet<Game>        Games        => Set<Game>();
    public DbSet<GameLike>    GameLikes    => Set<GameLike>();
    public DbSet<GameComment> GameComments => Set<GameComment>();
    public DbSet<GameScore>   GameScores   => Set<GameScore>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // PublishedBuild
        builder.Entity<PublishedBuild>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.BuildJson).HasColumnType("text");
            e.Property(x => x.TotalPrice).HasColumnType("decimal(12,2)");
            e.HasMany(x => x.Likes).WithOne(x => x.Build)
                .HasForeignKey(x => x.BuildId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Comments).WithOne(x => x.Build)
                .HasForeignKey(x => x.BuildId).OnDelete(DeleteBehavior.Cascade);
        });

        // BuildLike — one user, one like per build
        builder.Entity<BuildLike>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.BuildId, x.UserId }).IsUnique();
        });

        // BuildComment
        builder.Entity<BuildComment>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Content).HasMaxLength(1000).IsRequired();
        });

        // Conversation — unique pair
        builder.Entity<Conversation>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasMany(x => x.Messages).WithOne(x => x.Conversation)
                .HasForeignKey(x => x.ConversationId).OnDelete(DeleteBehavior.Cascade);
        });

        // DirectMessage
        builder.Entity<DirectMessage>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Content).HasMaxLength(4000).IsRequired();
        });

        // Game
        builder.Entity<Game>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(120).IsRequired();
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.GameHtml).HasColumnType("text");
            e.HasMany(x => x.Likes).WithOne(x => x.Game)
                .HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Cascade);
            e.HasMany(x => x.Comments).WithOne(x => x.Game)
                .HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Cascade);
        });

        // GameLike — unique
        builder.Entity<GameLike>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.GameId, x.UserId }).IsUnique();
        });

        // GameComment
        builder.Entity<GameComment>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Content).HasMaxLength(1000).IsRequired();
        });

        // GameScore — one personal-best record per (game, user)
        builder.Entity<GameScore>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => new { x.GameId, x.UserId }).IsUnique();
            e.Property(x => x.UserName).HasMaxLength(100);
        });
    }
}
