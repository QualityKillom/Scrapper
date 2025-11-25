using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.Repositories;
using Infrastructure_Scrapper.Repositories.LinkEntities;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ============= DB
builder.Services.AddDbContext<ServiceDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"),
        npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "parser")));


// ============= Repositories
builder.Services.AddScoped<LinkRepository>();

// ============= Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();


// ===============================================
//    ЛУЧШИЙ ВАРИАНТ API: один endpoint вместо 10 
// ===============================================

app.MapGet("/links",
        async (
            LinkRepository repo,
            Guid? shopId,
            Guid? categoryId,
            bool? isActive
        ) =>
        {
            var result = await repo.GetLinksAsync(shopId, categoryId, isActive);
            return Results.Ok(result);
        })
    .WithName("GetLinks")
    .WithOpenApi()
    .WithDescription("Получение ссылок с поддержкой фильтрации: shopId, categoryId, isActive");

app.Run();