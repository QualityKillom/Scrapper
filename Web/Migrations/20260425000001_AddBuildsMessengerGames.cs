using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Web.Migrations
{
    /// <inheritdoc />
    public partial class AddBuildsMessengerGames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── PublishedBuilds ──────────────────────────────────────────
            migrationBuilder.CreateTable(
                name: "PublishedBuilds",
                columns: table => new
                {
                    Id             = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorId       = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorName     = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    Name           = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description    = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false, defaultValue: ""),
                    BuildJson      = table.Column<string>(type: "text", nullable: false, defaultValue: "{}"),
                    TotalPrice     = table.Column<decimal>(type: "decimal(12,2)", nullable: false),
                    ComponentCount = table.Column<int>(type: "integer", nullable: false),
                    ViewCount      = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    CreatedAt      = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt      = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table => { table.PrimaryKey("PK_PublishedBuilds", x => x.Id); });

            migrationBuilder.CreateTable(
                name: "BuildLikes",
                columns: table => new
                {
                    Id        = table.Column<Guid>(type: "uuid", nullable: false),
                    BuildId   = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId    = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BuildLikes", x => x.Id);
                    table.ForeignKey("FK_BuildLikes_PublishedBuilds", x => x.BuildId,
                        "PublishedBuilds", "Id", onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex("IX_BuildLikes_BuildId_UserId", "BuildLikes",
                new[] { "BuildId", "UserId" }, unique: true);

            migrationBuilder.CreateTable(
                name: "BuildComments",
                columns: table => new
                {
                    Id         = table.Column<Guid>(type: "uuid", nullable: false),
                    BuildId    = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorId   = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorName = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    Content    = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt  = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BuildComments", x => x.Id);
                    table.ForeignKey("FK_BuildComments_PublishedBuilds", x => x.BuildId,
                        "PublishedBuilds", "Id", onDelete: ReferentialAction.Cascade);
                });

            // ── Conversations / DirectMessages ───────────────────────────
            migrationBuilder.CreateTable(
                name: "Conversations",
                columns: table => new
                {
                    Id             = table.Column<Guid>(type: "uuid", nullable: false),
                    User1Id        = table.Column<Guid>(type: "uuid", nullable: false),
                    User2Id        = table.Column<Guid>(type: "uuid", nullable: false),
                    User1Name      = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    User2Name      = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    CreatedAt      = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastMessageAt  = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table => { table.PrimaryKey("PK_Conversations", x => x.Id); });

            migrationBuilder.CreateTable(
                name: "DirectMessages",
                columns: table => new
                {
                    Id             = table.Column<Guid>(type: "uuid", nullable: false),
                    ConversationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SenderId       = table.Column<Guid>(type: "uuid", nullable: false),
                    SenderName     = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    Content        = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    IsRead         = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    CreatedAt      = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DirectMessages", x => x.Id);
                    table.ForeignKey("FK_DirectMessages_Conversations", x => x.ConversationId,
                        "Conversations", "Id", onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex("IX_DirectMessages_ConversationId", "DirectMessages", "ConversationId");

            // ── Games ────────────────────────────────────────────────────
            migrationBuilder.CreateTable(
                name: "Games",
                columns: table => new
                {
                    Id            = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorId      = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorName    = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    Title         = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description   = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false, defaultValue: ""),
                    GameHtml      = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    CoverImageUrl = table.Column<string>(type: "text", nullable: true),
                    Genre         = table.Column<string>(type: "text", nullable: false, defaultValue: "Other"),
                    PlayCount     = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    IsPublished   = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAt     = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt     = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table => { table.PrimaryKey("PK_Games", x => x.Id); });

            migrationBuilder.CreateTable(
                name: "GameLikes",
                columns: table => new
                {
                    Id        = table.Column<Guid>(type: "uuid", nullable: false),
                    GameId    = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId    = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GameLikes", x => x.Id);
                    table.ForeignKey("FK_GameLikes_Games", x => x.GameId,
                        "Games", "Id", onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex("IX_GameLikes_GameId_UserId", "GameLikes",
                new[] { "GameId", "UserId" }, unique: true);

            migrationBuilder.CreateTable(
                name: "GameComments",
                columns: table => new
                {
                    Id         = table.Column<Guid>(type: "uuid", nullable: false),
                    GameId     = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorId   = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorName = table.Column<string>(type: "text", nullable: false, defaultValue: ""),
                    Content    = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt  = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GameComments", x => x.Id);
                    table.ForeignKey("FK_GameComments_Games", x => x.GameId,
                        "Games", "Id", onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable("GameComments");
            migrationBuilder.DropTable("GameLikes");
            migrationBuilder.DropTable("Games");
            migrationBuilder.DropTable("DirectMessages");
            migrationBuilder.DropTable("Conversations");
            migrationBuilder.DropTable("BuildComments");
            migrationBuilder.DropTable("BuildLikes");
            migrationBuilder.DropTable("PublishedBuilds");
        }
    }
}
