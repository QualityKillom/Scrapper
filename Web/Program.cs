using Contracts.CategoryDtos;
using Web.Services;
using Contracts.CategoryDtos.Validations;
using Contracts.LinkDtos;
using Contracts.LinkDtos.Validations;
using Contracts.LinkTypeDtos;
using Contracts.LinkTypeDtos.Validations;
using Contracts.SettingDtos;
using Contracts.SettingDtos.Validations;
using Contracts.ShopDtos;
using Contracts.ShopDtos.Validations;
using FluentValidation;
using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.Repositories.LinkEntities;
using Infrastructure_Scrapper.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Web.DAL;
using Web.Identity.Entities;
using WebApplication1.Identity.Entities;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

// ── Databases ──────────────────────────────────────────────────────────
builder.Services.AddDbContext<ServiceDbContext>(o =>
    o.UseNpgsql(config.GetConnectionString("DefaultConnection")));

builder.Services.AddDbContext<WebDbContext>(o =>
    o.UseNpgsql(config.GetConnectionString("DefaultConnection")));

// ── Identity ───────────────────────────────────────────────────────────
builder.Services
    .AddIdentity<WebUser, IdentityRole<Guid>>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireDigit = false;
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<WebDbContext>()
    .AddDefaultTokenProviders();

// ── JWT Bearer + Google OAuth (single AddAuthentication chain) ─────────
var jwtKey      = config["Jwt:Key"]!;
var jwtIssuer   = config["Jwt:Issuer"]!;
var jwtAudience = config["Jwt:Audience"]!;

var authBuilder = builder.Services
    .AddAuthentication()
    .AddJwtBearer("Bearer", options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = jwtIssuer,
            ValidAudience            = jwtAudience,
            IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

// Google OAuth — только если ClientId задан
var googleClientId = config["Google:ClientId"];
if (!string.IsNullOrEmpty(googleClientId))
{
    authBuilder.AddGoogle(options =>
    {
        options.ClientId     = googleClientId;
        options.ClientSecret = config["Google:ClientSecret"] ?? "";
        // CallbackPath defaults to /signin-google
        // Registered in Google Console: http://localhost:5276/signin-google
    });
}

// ── App services ───────────────────────────────────────────────────────
builder.Services.AddScoped<LinkRepository>();
builder.Services.AddScoped<Infrastructure_Scrapper.Repositories.Forum.ForumRepository>();
builder.Services.AddScoped<Infrastructure_Scrapper.Repositories.Marketplace.MarketplaceRepository>();
builder.Services.AddScoped<Infrastructure_Scrapper.Repositories.Components.ComponentRepository>();
builder.Services.AddScoped<IScraperService, ScraperService>();
builder.Services.AddSingleton<ScraperCancellation>();
builder.Services.AddHttpClient("Scraper", c => c.Timeout = TimeSpan.FromSeconds(30))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        AutomaticDecompression = System.Net.DecompressionMethods.GZip
                               | System.Net.DecompressionMethods.Deflate
                               | System.Net.DecompressionMethods.Brotli,
        AllowAutoRedirect = true
    });

builder.Logging.AddConsole();

builder.Services.AddMemoryCache();
builder.Services.AddHybridCache(options =>
{
    options.MaximumPayloadBytes       = 1024 * 1024;
    options.MaximumKeyLength          = 1024;
    options.DefaultEntryOptions = new HybridCacheEntryOptions
    {
        Expiration            = TimeSpan.FromMinutes(5),
        LocalCacheExpiration  = TimeSpan.FromMinutes(1)
    };
});

builder.Services.AddScoped<IValidator<CreateShopRequest>,     CreateShopRequestValidation>();
builder.Services.AddScoped<IValidator<CreateCategoryRequest>, CreateCategoryRequestValidation>();
builder.Services.AddScoped<IValidator<CreateLinkTypeRequest>, CreateLinkTypeRequestValidation>();
builder.Services.AddScoped<IValidator<CreateSettingRequest>,  CreateSettingRequestValidation>();
builder.Services.AddScoped<IValidator<CreateLinkRequest>,     CreateLinkRequestValidation>();

// ProductsController registered for DI (so warmup service can use it directly)
builder.Services.AddScoped<Web.Controllers.ProductsController>();

// Startup cache warmup
builder.Services.AddHostedService<Web.Services.StartupWarmupService>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

// ── DB migrations & seed ───────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ServiceDbContext>();
    await db.Database.ExecuteSqlRawAsync("""
        ALTER TABLE "Category" DROP COLUMN IF EXISTS "SettingId1";
    """);
    await db.Database.ExecuteSqlRawAsync("""
        ALTER TABLE "Component"
            ADD COLUMN IF NOT EXISTS "Url"         varchar(2000),
            ADD COLUMN IF NOT EXISTS "Price"       numeric(12,2),
            ADD COLUMN IF NOT EXISTS "ImageUrl"    varchar(2000),
            ADD COLUMN IF NOT EXISTS "SpecsJson"   text NOT NULL DEFAULT '{{}}',
            ADD COLUMN IF NOT EXISTS "IsAvailable" boolean;
    """);
    await db.Database.ExecuteSqlRawAsync("""
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_Component_Url"
            ON "Component" ("Url")
            WHERE "Url" IS NOT NULL;
    """);
    await db.Database.ExecuteSqlRawAsync("""
        DROP INDEX IF EXISTS "IX_Component_ShopId_Name";
    """);
    await db.Database.ExecuteSqlRawAsync("""
        ALTER TABLE "Component"
            ADD COLUMN IF NOT EXISTS "ImagesJson" text NOT NULL DEFAULT '[]';
    """);
    await db.Database.ExecuteSqlRawAsync("""
        CREATE TABLE IF NOT EXISTS "ScrapingStash" (
            "Id"        uuid         NOT NULL,
            "Url"       varchar(2000) NOT NULL,
            "ShopName"  varchar(200)  NOT NULL,
            "Reason"    varchar(500)  NOT NULL,
            "ScrapedAt" timestamptz  NOT NULL DEFAULT now(),
            CONSTRAINT "PK_ScrapingStash" PRIMARY KEY ("Id")
        );
    """);
    await DataSeeder.SeedAsync(db);

    // Apply Forum + Marketplace migration safely
    await db.Database.ExecuteSqlRawAsync("""
        CREATE TABLE IF NOT EXISTS "ForumCategories" (
            "Id" uuid NOT NULL, "Name" varchar(100) NOT NULL, "Description" varchar(500) NOT NULL DEFAULT '',
            "Icon" varchar(50) NOT NULL DEFAULT 'fa-comments', "SortOrder" int NOT NULL DEFAULT 0,
            "IsActive" boolean NOT NULL DEFAULT true, "CreatedAt" timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT "PK_ForumCategories" PRIMARY KEY ("Id")
        );
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_ForumCategories_Name" ON "ForumCategories"("Name");

        CREATE TABLE IF NOT EXISTS "Tags" (
            "Id" uuid NOT NULL, "Name" varchar(50) NOT NULL, "Color" varchar(20) NOT NULL DEFAULT '#7c4dff',
            "CreatedAt" timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT "PK_Tags" PRIMARY KEY ("Id")
        );
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_Tags_Name" ON "Tags"("Name");

        CREATE TABLE IF NOT EXISTS "Threads" (
            "Id" uuid NOT NULL, "CategoryId" uuid NOT NULL, "AuthorId" uuid NOT NULL,
            "Title" varchar(300) NOT NULL, "Content" varchar(10000) NOT NULL,
            "IsPinned" boolean NOT NULL DEFAULT false, "IsLocked" boolean NOT NULL DEFAULT false,
            "IsActive" boolean NOT NULL DEFAULT true, "ViewCount" int NOT NULL DEFAULT 0,
            "CreatedAt" timestamptz NOT NULL DEFAULT now(), "UpdatedAt" timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT "PK_Threads" PRIMARY KEY ("Id"),
            CONSTRAINT "FK_Threads_ForumCategories" FOREIGN KEY ("CategoryId") REFERENCES "ForumCategories"("Id") ON DELETE CASCADE
        );
        CREATE INDEX IF NOT EXISTS "IX_Threads_CategoryId" ON "Threads"("CategoryId");
        CREATE INDEX IF NOT EXISTS "IX_Threads_AuthorId"   ON "Threads"("AuthorId");
        CREATE INDEX IF NOT EXISTS "IX_Threads_CreatedAt"  ON "Threads"("CreatedAt");
        ALTER TABLE "Threads" ADD COLUMN IF NOT EXISTS "ImageUrl" varchar(1000) NULL;

        CREATE TABLE IF NOT EXISTS "ThreadTags" (
            "ThreadId" uuid NOT NULL, "TagId" uuid NOT NULL,
            CONSTRAINT "PK_ThreadTags" PRIMARY KEY ("ThreadId", "TagId"),
            CONSTRAINT "FK_ThreadTags_Thread" FOREIGN KEY ("ThreadId") REFERENCES "Threads"("Id") ON DELETE CASCADE,
            CONSTRAINT "FK_ThreadTags_Tag"    FOREIGN KEY ("TagId")    REFERENCES "Tags"("Id")    ON DELETE CASCADE
        );

        CREATE TABLE IF NOT EXISTS "Posts" (
            "Id" uuid NOT NULL, "ThreadId" uuid NOT NULL, "AuthorId" uuid NOT NULL,
            "Content" varchar(10000) NOT NULL, "IsActive" boolean NOT NULL DEFAULT true,
            "CreatedAt" timestamptz NOT NULL DEFAULT now(), "UpdatedAt" timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT "PK_Posts" PRIMARY KEY ("Id"),
            CONSTRAINT "FK_Posts_Thread" FOREIGN KEY ("ThreadId") REFERENCES "Threads"("Id") ON DELETE CASCADE
        );
        CREATE INDEX IF NOT EXISTS "IX_Posts_ThreadId" ON "Posts"("ThreadId");
        CREATE INDEX IF NOT EXISTS "IX_Posts_AuthorId" ON "Posts"("AuthorId");

        CREATE TABLE IF NOT EXISTS "PostLikes" (
            "PostId" uuid NOT NULL, "UserId" uuid NOT NULL,
            "CreatedAt" timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT "PK_PostLikes" PRIMARY KEY ("PostId","UserId"),
            CONSTRAINT "FK_PostLikes_Post" FOREIGN KEY ("PostId") REFERENCES "Posts"("Id") ON DELETE CASCADE
        );

        CREATE TABLE IF NOT EXISTS "PcListings" (
            "Id" uuid NOT NULL, "SellerId" uuid NOT NULL, "Title" varchar(200) NOT NULL,
            "Description" varchar(5000) NOT NULL DEFAULT '', "Price" decimal(12,2) NOT NULL,
            "ImageUrl" varchar(500), "Status" text NOT NULL DEFAULT 'Active',
            "Condition" varchar(20) NOT NULL DEFAULT 'Used', "ContactPhone" varchar(30),
            "ContactCity" varchar(100), "ViewCount" int NOT NULL DEFAULT 0,
            "CreatedAt" timestamptz NOT NULL DEFAULT now(), "UpdatedAt" timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT "PK_PcListings" PRIMARY KEY ("Id")
        );
        CREATE INDEX IF NOT EXISTS "IX_PcListings_SellerId"  ON "PcListings"("SellerId");
        CREATE INDEX IF NOT EXISTS "IX_PcListings_Status"    ON "PcListings"("Status");
        CREATE INDEX IF NOT EXISTS "IX_PcListings_CreatedAt" ON "PcListings"("CreatedAt");

        CREATE TABLE IF NOT EXISTS "ListingComponents" (
            "Id" uuid NOT NULL, "ListingId" uuid NOT NULL,
            "CategoryName" varchar(100) NOT NULL, "ComponentName" varchar(300) NOT NULL,
            "ComponentUrl" varchar(500), "ComponentId" uuid,
            CONSTRAINT "PK_ListingComponents" PRIMARY KEY ("Id"),
            CONSTRAINT "FK_ListingComponents_Listing" FOREIGN KEY ("ListingId") REFERENCES "PcListings"("Id") ON DELETE CASCADE
        );
    """);

    // ── Support tickets ───────────────────────────────────────────────
    await db.Database.ExecuteSqlRawAsync("""
        CREATE TABLE IF NOT EXISTS "SupportTicket" (
            "Id"              uuid NOT NULL,
            "UserId"          uuid NOT NULL,
            "Subject"         varchar(300) NOT NULL,
            "AssignedStaffId" uuid,
            "Status"          integer NOT NULL DEFAULT 0,
            "Rating"          integer,
            "RatedAt"         timestamp with time zone,
            "CreatedAt"       timestamp with time zone NOT NULL DEFAULT now(),
            "UpdatedAt"       timestamp with time zone NOT NULL DEFAULT now(),
            "ClosedAt"        timestamp with time zone,
            CONSTRAINT "PK_SupportTicket" PRIMARY KEY ("Id")
        );
        CREATE INDEX IF NOT EXISTS "IX_SupportTicket_UserId"          ON "SupportTicket" ("UserId");
        CREATE INDEX IF NOT EXISTS "IX_SupportTicket_AssignedStaffId" ON "SupportTicket" ("AssignedStaffId");
        CREATE INDEX IF NOT EXISTS "IX_SupportTicket_Status"          ON "SupportTicket" ("Status");
        CREATE INDEX IF NOT EXISTS "IX_SupportTicket_CreatedAt"       ON "SupportTicket" ("CreatedAt");

        CREATE TABLE IF NOT EXISTS "SupportMessage" (
            "Id"          uuid NOT NULL,
            "TicketId"    uuid NOT NULL,
            "SenderId"    uuid NOT NULL,
            "IsFromStaff" boolean NOT NULL DEFAULT false,
            "Text"        varchar(5000) NOT NULL,
            "CreatedAt"   timestamp with time zone NOT NULL DEFAULT now(),
            CONSTRAINT "PK_SupportMessage" PRIMARY KEY ("Id"),
            CONSTRAINT "FK_SupportMessage_Ticket" FOREIGN KEY ("TicketId")
                REFERENCES "SupportTicket"("Id") ON DELETE CASCADE
        );
        CREATE INDEX IF NOT EXISTS "IX_SupportMessage_TicketId"  ON "SupportMessage" ("TicketId");
        CREATE INDEX IF NOT EXISTS "IX_SupportMessage_SenderId" ON "SupportMessage" ("SenderId");
        CREATE INDEX IF NOT EXISTS "IX_SupportMessage_CreatedAt" ON "SupportMessage" ("CreatedAt");
    """);

    var webDb = scope.ServiceProvider.GetRequiredService<WebDbContext>();

    // ── AccentColor column for users ─────────────────────────────────
    await webDb.Database.ExecuteSqlRawAsync("""
        ALTER TABLE "AspNetUsers" ADD COLUMN IF NOT EXISTS "AccentColor" text NULL;
    """);

    // ── Builds / Messenger / Games tables ───────────────────────────
    await webDb.Database.ExecuteSqlRawAsync("""
        CREATE TABLE IF NOT EXISTS "PublishedBuilds" (
            "Id"             uuid         NOT NULL,
            "AuthorId"       uuid         NOT NULL,
            "AuthorName"     text         NOT NULL DEFAULT '',
            "Name"           varchar(100) NOT NULL,
            "Description"    varchar(2000) NOT NULL DEFAULT '',
            "BuildJson"      text         NOT NULL DEFAULT '{{}}',
            "TotalPrice"     decimal(12,2) NOT NULL DEFAULT 0,
            "ComponentCount" integer      NOT NULL DEFAULT 0,
            "ViewCount"      integer      NOT NULL DEFAULT 0,
            "CreatedAt"      timestamptz  NOT NULL DEFAULT now(),
            "UpdatedAt"      timestamptz  NOT NULL DEFAULT now(),
            CONSTRAINT "PK_PublishedBuilds" PRIMARY KEY ("Id")
        );
        CREATE TABLE IF NOT EXISTS "BuildLikes" (
            "Id"        uuid NOT NULL,
            "BuildId"   uuid NOT NULL,
            "UserId"    uuid NOT NULL,
            "CreatedAt" timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT "PK_BuildLikes" PRIMARY KEY ("Id"),
            CONSTRAINT "FK_BuildLikes_PublishedBuilds" FOREIGN KEY ("BuildId") REFERENCES "PublishedBuilds"("Id") ON DELETE CASCADE
        );
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_BuildLikes_BuildId_UserId" ON "BuildLikes"("BuildId","UserId");
        CREATE TABLE IF NOT EXISTS "BuildComments" (
            "Id"         uuid NOT NULL,
            "BuildId"    uuid NOT NULL,
            "AuthorId"   uuid NOT NULL,
            "AuthorName" text NOT NULL DEFAULT '',
            "Content"    varchar(1000) NOT NULL,
            "CreatedAt"  timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT "PK_BuildComments" PRIMARY KEY ("Id"),
            CONSTRAINT "FK_BuildComments_PublishedBuilds" FOREIGN KEY ("BuildId") REFERENCES "PublishedBuilds"("Id") ON DELETE CASCADE
        );
        CREATE TABLE IF NOT EXISTS "Conversations" (
            "Id"            uuid NOT NULL,
            "User1Id"       uuid NOT NULL,
            "User2Id"       uuid NOT NULL,
            "User1Name"     text NOT NULL DEFAULT '',
            "User2Name"     text NOT NULL DEFAULT '',
            "CreatedAt"     timestamptz NOT NULL DEFAULT now(),
            "LastMessageAt" timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT "PK_Conversations" PRIMARY KEY ("Id")
        );
        CREATE TABLE IF NOT EXISTS "DirectMessages" (
            "Id"             uuid NOT NULL,
            "ConversationId" uuid NOT NULL,
            "SenderId"       uuid NOT NULL,
            "SenderName"     text NOT NULL DEFAULT '',
            "Content"        varchar(4000) NOT NULL,
            "IsRead"         boolean NOT NULL DEFAULT false,
            "CreatedAt"      timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT "PK_DirectMessages" PRIMARY KEY ("Id"),
            CONSTRAINT "FK_DirectMessages_Conversations" FOREIGN KEY ("ConversationId") REFERENCES "Conversations"("Id") ON DELETE CASCADE
        );
        CREATE INDEX IF NOT EXISTS "IX_DirectMessages_ConversationId" ON "DirectMessages"("ConversationId");
        CREATE TABLE IF NOT EXISTS "Games" (
            "Id"            uuid NOT NULL,
            "AuthorId"      uuid NOT NULL,
            "AuthorName"    text NOT NULL DEFAULT '',
            "Title"         varchar(120) NOT NULL,
            "Description"   varchar(2000) NOT NULL DEFAULT '',
            "GameHtml"      text NOT NULL DEFAULT '',
            "CoverImageUrl" text,
            "Genre"         text NOT NULL DEFAULT 'Other',
            "PlayCount"     integer NOT NULL DEFAULT 0,
            "IsPublished"   boolean NOT NULL DEFAULT true,
            "CreatedAt"     timestamptz NOT NULL DEFAULT now(),
            "UpdatedAt"     timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT "PK_Games" PRIMARY KEY ("Id")
        );
        CREATE TABLE IF NOT EXISTS "GameLikes" (
            "Id"        uuid NOT NULL,
            "GameId"    uuid NOT NULL,
            "UserId"    uuid NOT NULL,
            "CreatedAt" timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT "PK_GameLikes" PRIMARY KEY ("Id"),
            CONSTRAINT "FK_GameLikes_Games" FOREIGN KEY ("GameId") REFERENCES "Games"("Id") ON DELETE CASCADE
        );
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_GameLikes_GameId_UserId" ON "GameLikes"("GameId","UserId");
        CREATE TABLE IF NOT EXISTS "GameComments" (
            "Id"         uuid NOT NULL,
            "GameId"     uuid NOT NULL,
            "AuthorId"   uuid NOT NULL,
            "AuthorName" text NOT NULL DEFAULT '',
            "Content"    varchar(1000) NOT NULL,
            "CreatedAt"  timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT "PK_GameComments" PRIMARY KEY ("Id"),
            CONSTRAINT "FK_GameComments_Games" FOREIGN KEY ("GameId") REFERENCES "Games"("Id") ON DELETE CASCADE
        );
        CREATE TABLE IF NOT EXISTS "GameScores" (
            "Id"        uuid NOT NULL,
            "GameId"    uuid NOT NULL,
            "UserId"    uuid NOT NULL,
            "UserName"  varchar(100) NOT NULL DEFAULT '',
            "Score"     integer NOT NULL DEFAULT 0,
            "CreatedAt" timestamptz NOT NULL DEFAULT now(),
            "UpdatedAt" timestamptz NOT NULL DEFAULT now(),
            CONSTRAINT "PK_GameScores" PRIMARY KEY ("Id"),
            CONSTRAINT "FK_GameScores_Games" FOREIGN KEY ("GameId") REFERENCES "Games"("Id") ON DELETE CASCADE
        );
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_GameScores_GameId_UserId" ON "GameScores"("GameId","UserId");
        CREATE INDEX IF NOT EXISTS "IX_GameScores_Score" ON "GameScores"("Score" DESC);
    """);

    // ── Seed Tetris demo game ────────────────────────────────────────
    await WebGameSeeder.SeedTetrisAsync(webDb);

    // ── Seed roles ──────────────────────────────────────────────────
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
    foreach (var roleName in new[] { "Admin", "Moderator", "User" })
    {
        if (!await roleManager.RoleExistsAsync(roleName))
            await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
    }

    // Add new WebUser columns safely
    await webDb.Database.ExecuteSqlRawAsync("""
        ALTER TABLE "AspNetUsers"
            ADD COLUMN IF NOT EXISTS "Nick"        varchar(256),
            ADD COLUMN IF NOT EXISTS "Avatar"      varchar(2000),
            ADD COLUMN IF NOT EXISTS "Description" varchar(1000),
            ADD COLUMN IF NOT EXISTS "CreatedAt"   timestamp with time zone NOT NULL DEFAULT now(),
            ADD COLUMN IF NOT EXISTS "UpdatedAt"   timestamp with time zone NOT NULL DEFAULT now(),
            ADD COLUMN IF NOT EXISTS "IsActive"    boolean NOT NULL DEFAULT true;
    """);

    // Fix legacy CountComment column — set default 0 so inserts don't fail
    await webDb.Database.ExecuteSqlRawAsync("""
        DO $$
        BEGIN
            IF EXISTS (
                SELECT 1 FROM information_schema.columns
                WHERE table_name = 'AspNetUsers' AND column_name = 'CountComment'
            ) THEN
                ALTER TABLE "AspNetUsers"
                    ALTER COLUMN "CountComment" SET DEFAULT 0,
                    ALTER COLUMN "CountComment" SET NOT NULL;
                UPDATE "AspNetUsers" SET "CountComment" = 0 WHERE "CountComment" IS NULL;
            END IF;
        END $$;
    """);
}

// ── Middleware ─────────────────────────────────────────────────────────
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Pages}/{action=Main}/{id?}");

app.Run();
