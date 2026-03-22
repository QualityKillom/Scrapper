using Contracts.CategoryDtos;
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
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<WebDbContext>()
    .AddDefaultTokenProviders();

// ── JWT Bearer ─────────────────────────────────────────────────────────
var jwtKey   = config["Jwt:Key"]!;
var jwtIssuer = config["Jwt:Issuer"]!;
var jwtAudience = config["Jwt:Audience"]!;

builder.Services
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
    })
    ;

// Google OAuth — только если ClientId задан
var googleClientId = config["Google:ClientId"];
if (!string.IsNullOrEmpty(googleClientId))
{
    builder.Services.AddAuthentication()
        .AddGoogle(options =>
        {
            options.ClientId     = googleClientId;
            options.ClientSecret = config["Google:ClientSecret"] ?? "";
            // CallbackPath defaults to /signin-google — do NOT change to a controller action,
            // the middleware must handle it before MVC routing to preserve the state cookie.
        });
}

// ── App services ───────────────────────────────────────────────────────
builder.Services.AddScoped<LinkRepository>();
builder.Services.AddScoped<IScraperService, ScraperService>();
builder.Services.AddSingleton<ScraperCancellation>();
builder.Services.AddHttpClient("Scraper", c => c.Timeout = TimeSpan.FromSeconds(30));

builder.Logging.AddConsole();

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
            ADD COLUMN IF NOT EXISTS "Url"       varchar(2000),
            ADD COLUMN IF NOT EXISTS "Price"     numeric(12,2),
            ADD COLUMN IF NOT EXISTS "ImageUrl"  varchar(2000),
            ADD COLUMN IF NOT EXISTS "SpecsJson" text NOT NULL DEFAULT '{{}}';
    """);
    await db.Database.ExecuteSqlRawAsync("""
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_Component_Url"
            ON "Component" ("Url")
            WHERE "Url" IS NOT NULL;
    """);
    await db.Database.ExecuteSqlRawAsync("""
        DROP INDEX IF EXISTS "IX_Component_ShopId_Name";
    """);
    await DataSeeder.SeedAsync(db);

    // Add new WebUser columns safely
    var webDb = scope.ServiceProvider.GetRequiredService<WebDbContext>();
    await webDb.Database.ExecuteSqlRawAsync("""
        ALTER TABLE "AspNetUsers"
            ADD COLUMN IF NOT EXISTS "Nick"        varchar(256),
            ADD COLUMN IF NOT EXISTS "Avatar"      varchar(2000),
            ADD COLUMN IF NOT EXISTS "Description" varchar(1000),
            ADD COLUMN IF NOT EXISTS "CreatedAt"   timestamp with time zone NOT NULL DEFAULT now(),
            ADD COLUMN IF NOT EXISTS "UpdatedAt"   timestamp with time zone NOT NULL DEFAULT now(),
            ADD COLUMN IF NOT EXISTS "IsActive"    boolean NOT NULL DEFAULT true;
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
