namespace Web.Models.ViewModels.Trends;

public class TrendsViewModel
{
    public int TotalComponents { get; set; }
    public decimal? AvgCpuPrice { get; set; }
    public decimal? AvgGpuPrice { get; set; }
    public int TotalListings { get; set; }

    public List<TrendComponentRow> TopComponents { get; set; } = new();
    public List<CategoryStat> CategoryStats { get; set; } = new();

    // Raw price data for chart (by category name → list of prices)
    public List<decimal> CpuPrices { get; set; } = new();
    public List<decimal> GpuPrices { get; set; } = new();
}

public class TrendComponentRow
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public decimal? Price { get; set; }
    public string? Url { get; set; }
    public string Icon => CategoryName.ToLower() switch
    {
        var s when s.Contains("процессор") || s.Contains("cpu") => "fa-microchip",
        var s when s.Contains("видеокарт") || s.Contains("gpu") => "fa-tv",
        var s when s.Contains("память") || s.Contains("ram")    => "fa-memory",
        var s when s.Contains("материнск")                      => "fa-server",
        var s when s.Contains("ssd") || s.Contains("жёсткий")   => "fa-hdd",
        var s when s.Contains("блок питания") || s.Contains("psu") => "fa-plug",
        var s when s.Contains("корпус")                         => "fa-box",
        var s when s.Contains("охлаждение") || s.Contains("кулер") => "fa-wind",
        _                                                        => "fa-puzzle-piece"
    };
}

public class CategoryStat
{
    public string Name { get; set; } = "";
    public int Count { get; set; }
    public decimal? AvgPrice { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
}
