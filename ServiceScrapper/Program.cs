using Infrastructure.DAL;
using Microsoft.EntityFrameworkCore;
using ServiceScrapper.Controller;

var builder = Host.CreateApplicationBuilder(args);


builder.Services.AddDbContext<ServiceDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("LinkConnection")));

builder.Services.AddHttpClient<IHtmlScraper, HtmlScraper>();

var host = builder.Build();
host.Run();