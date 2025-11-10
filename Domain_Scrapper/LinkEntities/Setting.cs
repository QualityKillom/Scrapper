namespace Domain_Scrapper.LinkEntities;

public class Setting
{
    public Guid id { get; set; }
    public string SiteName { get; set; }
    public string Settings { get; set; }
    public DateTime CreatedAt { get; set; } 
    public DateTime UpdatedAt { get; set; }
    public bool IsActive { get; set; }
}