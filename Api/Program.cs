using Domain.Entities.ForLink;
using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.CategotyDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.LinkDtos;
using Infrastructure_Scrapper.LinkDTOs.EntitiesDtos.ShopDtos;
using Infrastructure_Scrapper.Repositories.LinkEntities;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ============= DB
builder.Services.AddDbContext<ServiceDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"),
        npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "public")));

// ============= Repositories
builder.Services.AddScoped<LinkRepository>();
builder.Services.AddScoped<ShopRepository>();
builder.Services.AddScoped<CategoryRepository>();
builder.Services.AddScoped<LinkTypeRepository>();


// Добавьте другие репозитории по мере создания

// ============= Swagger с документацией
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Infrastructure Scrapper API",
        Version = "v1",
        Description = "API для управления магазинами, ссылками, категориями и компонентами",
        Contact = new OpenApiContact
        {
            Name = "Support Team",
            Email = "support@example.com"
        }
    });

    // Группировка по тегам
    options.TagActionsBy(api => new[] { api.GroupName ?? "Default" });
    options.DocInclusionPredicate((name, api) => true);
});

var app = builder.Build();

// ============= Swagger UI
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Infrastructure Scrapper API v1");
        options.RoutePrefix = string.Empty; // Swagger на главной странице
        options.DocumentTitle = "Infrastructure Scrapper API";
        options.DefaultModelsExpandDepth(2);
        options.DefaultModelExpandDepth(2);
    });
}

app.UseHttpsRedirection();

// ===============================================
//    LINKS API
// ===============================================
var linksGroup = app.MapGroup("/api/links")
    .WithTags("Links")
    .WithOpenApi();

linksGroup.MapGet("/", async (
        LinkRepository repo,
        Guid? shopId,
        Guid? categoryId,
        Guid? linkTypeId,
        bool? isActive) =>
    {
        var result = await repo.GetLinksApiAsync(shopId, categoryId, isActive);
        return Results.Ok(result);
    })
    .WithName("GetLinks")
    .WithSummary("Получить список ссылок")
    .WithDescription("Получение ссылок с поддержкой фильтрации по магазину, категории, типу и статусу активности")
    .Produces<List<object>>(200)
    .Produces(400);

linksGroup.MapGet("/{id:guid}", async (Guid id, LinkRepository repo) =>
    {
        var link = await repo.GetByIdAsync(id);
        return link is not null ? Results.Ok(link) : Results.NotFound();
    })
    .WithName("GetLinkById")
    .WithSummary("Получить ссылку по ID")
    .Produces<object>(200)
    .Produces(404);

linksGroup.MapPost("/", async (CreateLinkRequest request, LinkRepository repo) =>
    {
        var link = await repo.CreateAsync(request);
        return Results.Created($"/api/links/{link.Id}", link);
    })
    .WithName("CreateLink")
    .WithSummary("Создать новую ссылку")
    .Produces<object>(201)
    .Produces(400);

linksGroup.MapPut("/{id:guid}", async (Guid id, UpdateLinkRequest request, LinkRepository repo) =>
    {
        var updated = await repo.UpdateAsync(id, request);
        return updated ? Results.NoContent() : Results.NotFound();
    })
    .WithName("UpdateLink")
    .WithSummary("Обновить ссылку")
    .Produces(204)
    .Produces(404);

linksGroup.MapDelete("/{id:guid}", async (Guid id, LinkRepository repo) =>
    {
        var deleted = await repo.DeleteAsync(id);
        return deleted ? Results.NoContent() : Results.NotFound();
    })
    .WithName("DeleteLink")
    .WithSummary("Удалить ссылку")
    .Produces(204)
    .Produces(404);

linksGroup.MapPatch("/{id:guid}/activate", async (Guid id, LinkRepository repo) =>
    {
        var activated = await repo.ActivateAsync(id);
        return activated ? Results.NoContent() : Results.NotFound();
    })
    .WithName("ActivateLink")
    .WithSummary("Активировать ссылку")
    .Produces(204)
    .Produces(404);

linksGroup.MapPatch("/{id:guid}/deactivate", async (Guid id, LinkRepository repo) =>
    {
        var deactivated = await repo.DeactivateAsync(id);
        return deactivated ? Results.NoContent() : Results.NotFound();
    })
    .WithName("DeactivateLink")
    .WithSummary("Деактивировать ссылку")
    .Produces(204)
    .Produces(404);

// ===============================================
//    SHOPS API (пример для других entities)
// ===============================================
var shopsGroup = app.MapGroup("/api/shops")
    .WithTags("Shops")
    .WithOpenApi();

shopsGroup.MapGet("/", async (ServiceDbContext db, bool? isActive) =>
    {
        var query = db.Set<Shop>().AsQueryable();
        
        if (isActive.HasValue)
            query = query.Where(s => s.IsActive == isActive.Value);
        
        var shops = await query.ToListAsync();
        return Results.Ok(shops);
    })
    .WithName("GetShops")
    .WithSummary("Получить список магазинов")
    .WithDescription("Получение магазинов с опциональной фильтрацией по статусу активности")
    .Produces<List<object>>(200);

shopsGroup.MapGet("/{id:guid}", async (Guid id, ServiceDbContext db) =>
    {
        var shop = await db.Set<Shop>()
            .Include(s => s.Links)
            .Include(s => s.Components)
            .FirstOrDefaultAsync(s => s.Id == id);
        
        return shop is not null ? Results.Ok(shop) : Results.NotFound();
    })
    .WithName("GetShopById")
    .WithSummary("Получить магазин по ID")
    .WithDescription("Возвращает магазин со всеми связанными ссылками и компонентами")
    .Produces<object>(200)
    .Produces(404);

shopsGroup.MapPost("/", async (CreateShopRequest request, ShopRepository repo) =>
    {
        var shop = await repo.CreateAsync(request);
        return Results.Created($"/api/shops/{shop.Id}", shop);
    })
    .WithName("AddShop")
    .WithSummary("Добавить магазин")
    .Produces<object>(201)
    .Produces(400);
// ===============================================
//    CATEGORIES API
// ===============================================
var categoriesGroup = app.MapGroup("/api/categories")
    .WithTags("Categories")
    .WithOpenApi();

categoriesGroup.MapGet("/", async (ServiceDbContext db, bool? isActive) =>
    {
        var query = db.Set<Category>().AsQueryable();
        
        if (isActive.HasValue)
            query = query.Where(c => c.IsActive == isActive.Value);
        
        var categories = await query.ToListAsync();
        return Results.Ok(categories);
    })
    .WithName("GetCategories")
    .WithSummary("Получить список категорий")
    .Produces<List<object>>(200);

categoriesGroup.MapGet("/{id:guid}", async (Guid id, ServiceDbContext db) =>
    {
        var category = await db.Set<Category>()
            .FirstOrDefaultAsync(c => c.Id == id);
        
        return category is not null ? Results.Ok(category) : Results.NotFound();
    })
    .WithName("GetCategoryById")
    .WithSummary("Получить категорию по ID")
    .Produces<object>(200)
    .Produces(404);

categoriesGroup.MapPost("/", async (CreateCategoryRequest request, CategoryRepository repo) =>
    {
        var category = await repo.CreateAsync(request);
        return Results.Created($"/api/categories/{category.Id}", category);
    })
    .WithName("AddCategory")
    .WithSummary("Добавить категорию")
    .Produces<object>(201)
    .Produces(400);
// ===============================================
//    COMPONENTS API
// ===============================================
var componentsGroup = app.MapGroup("/api/components")
    .WithTags("Components")
    .WithOpenApi();

componentsGroup.MapGet("/", async (
        ServiceDbContext db,
        Guid? shopId,
        Guid? categoryId,
        bool? isActive) =>
    {
        var query = db.Set<Domain.Entities.ForLink.Component>().AsQueryable();
        
        if (shopId.HasValue)
            query = query.Where(c => c.ShopId == shopId.Value);
        
        if (categoryId.HasValue)
            query = query.Where(c => c.CategoryId == categoryId.Value);
        
        if (isActive.HasValue)
            query = query.Where(c => c.IsActive == isActive.Value);
        
        var components = await query.ToListAsync();
        return Results.Ok(components);
    })
    .WithName("GetComponents")
    .WithSummary("Получить список компонентов")
    .WithDescription("Поддерживает фильтрацию по магазину, категории и статусу")
    .Produces<List<object>>(200);

// ===============================================
//    LINK TYPES API
// ===============================================
var linkTypesGroup = app.MapGroup("/api/link-types")
    .WithTags("Link Types")
    .WithOpenApi();

linkTypesGroup.MapGet("/", async (ServiceDbContext db, bool? isActive) =>
    {
        var query = db.Set<Domain.Entities.ForLink.LinkType>().AsQueryable();
        
        if (isActive.HasValue)
            query = query.Where(lt => lt.IsActive == isActive.Value);
        
        var linkTypes = await query.ToListAsync();
        return Results.Ok(linkTypes);
    })
    .WithName("GetLinkTypes")
    .WithSummary("Получить список типов ссылок")
    .Produces<List<object>>(200);

// ===============================================
//    SETTINGS API
// ===============================================
var settingsGroup = app.MapGroup("/api/settings")
    .WithTags("Settings")
    .WithOpenApi();

settingsGroup.MapGet("/", async (ServiceDbContext db, Guid? shopId) =>
    {
        var query = db.Set<Domain.LinkEntities.Setting>().AsQueryable();
        
        if (shopId.HasValue)
            query = query.Where(s => s.ShopId == shopId.Value);
        
        var settings = await query.ToListAsync();
        return Results.Ok(settings);
    })
    .WithName("GetSettings")
    .WithSummary("Получить настройки")
    .WithDescription("Получение настроек с опциональной фильтрацией по магазину")
    .Produces<List<object>>(200);

// ===============================================
//    HEALTH CHECK
// ===============================================
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }))
    .WithTags("Health")
    .WithName("HealthCheck")
    .WithSummary("Проверка работоспособности API")
    .ExcludeFromDescription();

app.Run();