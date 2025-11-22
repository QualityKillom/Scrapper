using Infrastructure_Scrapper.DAL;
using Infrastructure_Scrapper.Mapping;
using Infrastructure_Scrapper.Migrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ServiceScrapper.Controller;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddAutoMapper(typeof(MappingProfile));

// Настраиваем DbContext для подключения к PostgreSQL
builder.Services.AddDbContext<ServiceDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("LinkConnection")));

// Регистрируем фоновую службу для парсинга
builder.Services.AddHostedService<Scrapping>();

var host = builder.Build();
host.Run();