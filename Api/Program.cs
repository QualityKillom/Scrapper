using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.Mapping;
using Infrastructure_Scrapper.Repositories;
using Infrastructure_Scrapper.Repositories.LinkEntities;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddScoped<RepositoryDefaultLink>();
builder.Services.AddScoped<RepositoryCaseLink>();
builder.Services.AddScoped<RepositoryCPULink>();
builder.Services.AddScoped<RepositoryGPULink>();
builder.Services.AddScoped<RepositoryMotherboardLink>();
builder.Services.AddScoped<RepositoryPcCoolingLink>();
builder.Services.AddScoped<RepositoryPSULink>();
builder.Services.AddScoped<RepositoryRAMLink>();
builder.Services.AddScoped<RepositoryStorageDeviceLink>();
builder.Services.AddDbContext<ServiceDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddAutoMapper(typeof(MappingProfile));
var app = builder.Build();
// Регистрация репозитория

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Эндпоинты для ReferenceLink
app.MapGet("/referencelinks/default", async (RepositoryDefaultLink repo) =>
    {
        var links = await repo.GetDefaultLinksAsync();
        return Results.Ok(links);
    })
    .WithName("GetDefaultLinks")
    .WithOpenApi();

app.MapGet("/referencelinks/case", async (RepositoryCaseLink repo) =>
    {
        var links = await repo.GetCaseLinksAsync();
        return Results.Ok(links);
    })
    .WithName("GetCaseLinks")
    .WithOpenApi();

app.MapGet("/referencelinks/cpu", async (RepositoryCPULink repo) =>
    {
        var links = await repo.GetCpuLinksAsync();
        return Results.Ok(links);
    })
    .WithName("GetCpuLinks")
    .WithOpenApi();

app.MapGet("/referencelinks/gpu", async (RepositoryGPULink repo) =>
    {
        var links = await repo.GetGpuLinksAsync();
        return Results.Ok(links);
    })
    .WithName("GetGpuLinks")
    .WithOpenApi();

app.MapGet("/referencelinks/motherboard", async (RepositoryMotherboardLink repo) =>
    {
        var links = await repo.GetMotherboardLinksAsync();
        return Results.Ok(links);
    })
    .WithName("GetMotherboardLinks")
    .WithOpenApi();

app.MapGet("/referencelinks/pc-cooling-system", async (RepositoryPcCoolingLink repo) =>
    {
        var links = await repo.GetPcCoolingSystemLinksAsync();
        return Results.Ok(links);
    })
    .WithName("GetPcCoolingSystemLinks")
    .WithOpenApi();

app.MapGet("/referencelinks/psu", async (RepositoryPSULink repo) =>
    {
        var links = await repo.GetPsuLinksAsync();
        return Results.Ok(links);
    })
    .WithName("GetPsuLinks")
    .WithOpenApi();

app.MapGet("/referencelinks/ram", async (RepositoryRAMLink repo) =>
    {
        var links = await repo.GetRamLinksAsync();
        return Results.Ok(links);
    })
    .WithName("GetRamLinks")
    .WithOpenApi();

app.MapGet("/referencelinks/storage-device", async (RepositoryStorageDeviceLink repo) =>
    {
        var links = await repo.GetStorageDeviceLinksAsync();
        return Results.Ok(links);
    })
    .WithName("GetStorageDeviceLinks")
    .WithOpenApi();
app.Run();