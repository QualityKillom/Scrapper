using Infrastructure_Scrapper.DAL;
using Microsoft.EntityFrameworkCore;
using ServiceScrapper.Controller;


var builder = Host.CreateApplicationBuilder(args);

// Настраиваем DbContext для подключения к PostgreSQL
builder.Services.AddDbContext<ServiceDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("LinkConnection")));
builder.Services.AddHttpClient();  // Для HttpClientFactory
builder.Services.AddScoped<ParsingService>();



var host = builder.Build();
host.Run();