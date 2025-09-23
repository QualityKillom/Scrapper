namespace Domain.Entities;

public class GPU
{
    public Guid Id { get; set; }
    public string Model { get; set; } 
    public string Resolution { get; set; } 
    public string ProcessorManufacturer { get; set; } 
    public string GraphicsChip { get; set; } 
    public int MemorySizeGB { get; set; }
    public string MemoryType { get; set; }
    public int MemoryBitWidth { get; set; }
    public int MemoryFrequencyMHz { get; set; }
    public string ProcessorFrequency { get; set; }
    public string Connectors { get; set; }
    public int RecommendedPSUWattage { get; set; }
    public string Cooling { get; set; }
    public string ExternalConnectors { get; set; }
    public int WarrantyMonths { get; set; }
    public string ProductUrl { get; set; }
}