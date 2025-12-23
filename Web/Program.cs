using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.Repositories.LinkEntities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Hybrid;
using Web.DAL;
using Web.Identity.Entities;
using WebApplication1.Identity;
using WebApplication1.Identity.Entities;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddDbContext<ServiceDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddDbContext<WebDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<LinkRepository>();
builder.Services.AddScoped<ShopRepository>();


builder.Services
    .AddIdentity<WebUser, IdentityRole<Guid>>(options =>
    {
        options.Password.RequiredLength = 8;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<WebDbContext>()
    .AddDefaultTokenProviders();
// Add services to the container.

builder.Logging.AddConsole();
builder.Services.AddHybridCache(); // Основная регистрация HybridCache

// Опционально: Настройте опции, если нужно (например, максимальный размер кэша)
builder.Services.AddHybridCache(options =>
{
    options.MaximumPayloadBytes = 1024 * 1024; // 1 MB, настройте под нужды
    options.MaximumKeyLength = 1024;
    options.DefaultEntryOptions = new HybridCacheEntryOptions
    {
        Expiration = TimeSpan.FromMinutes(5), // Глобальный TTL
        LocalCacheExpiration = TimeSpan.FromMinutes(1) // L1-кэш
    };
});

builder.Services.AddControllersWithViews();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Pages}/{action=Main}/{id?}");
app.Run(); 

