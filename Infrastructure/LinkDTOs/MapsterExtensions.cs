using Mapster;

namespace Infrastructure_Scrapper.LinkDTOs;

public static  class MapsterExtensions
{
    // Синхронный маппинг
    public static TDestination MapTo<TDestination>(this object source)
    {
        return source.Adapt<TDestination>();
    }

    // Маппинг с существующим объектом
    public static TDestination MapTo<TDestination>(this object source, TDestination destination)
    {
        return source.Adapt(destination);
    }

    // Маппинг коллекций
    public static List<TDestination> MapToList<TDestination>(this IEnumerable<object> source)
    {
        return source.Adapt<List<TDestination>>();
    }
}