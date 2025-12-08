using Infrastructure_Scrapper.LinkDTOs;
using Mapster;

namespace WebApplication1;

public class ProgramSetup
{
    public static void ConfigureMapster(WebApplicationBuilder builder)
    {
        // Вызовите конфигурацию
        MapsterConfiguration.Configure();
        
        // Зарегистрируйте Mapster в DI (опционально)
        builder.Services.AddSingleton(TypeAdapterConfig.GlobalSettings);
    }
}