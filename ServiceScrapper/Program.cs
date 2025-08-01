using Infrastructure.DAL;
using Microsoft.EntityFrameworkCore;
using ServiceScrapper.Controller;

var builder = Host.CreateApplicationBuilder(args);


builder.Services.AddDbContext<ServiceDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddSingleton<IHostedService, CaseController>();
builder.Services.AddHostedService<CaseController>();

var host = builder.Build();
host.Run();