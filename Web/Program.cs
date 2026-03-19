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

builder.Services.AddScoped<IValidator<CreateShopRequest>, CreateShopRequestValidation>();
builder.Services.AddScoped<IValidator<CreateCategoryRequest>, CreateCategoryRequestValidation>();
builder.Services.AddScoped<IValidator<CreateLinkTypeRequest>, CreateLinkTypeRequestValidation>();
builder.Services.AddScoped<IValidator<CreateSettingRequest>, CreateSettingRequestValidation>();
builder.Services.AddScoped<IValidator<CreateLinkRequest>, CreateLinkRequestValidation>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Удаляем устаревший столбец SettingId1, оставшийся от старой EF-модели
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ServiceDbContext>();
    await db.Database.ExecuteSqlRawAsync("""
        ALTER TABLE "Category" DROP COLUMN IF EXISTS "SettingId1";
    """);
}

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

