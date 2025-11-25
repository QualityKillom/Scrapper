using Infrastructure_Scrapper.DAL;
using Microsoft.EntityFrameworkCore;


var builder = Host.CreateApplicationBuilder(args);


// Настраиваем DbContext для подключения к PostgreSQL
builder.Services.AddDbContext<ServiceDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("LinkConnection")));



var host = builder.Build();
host.Run();