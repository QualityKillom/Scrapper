using Contracts;
using Mapster;
using Web.LinkDTOs;

namespace Web;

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