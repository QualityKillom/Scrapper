using Domain_Scrapper.LinkEntities;

namespace Domain_Scrapper.ValueObject;

public class Link
{
    public Guid id { get; set; }
    public string SiteName { get; set; }
    public string Url { get; set; }
    public DateTime CreatedAt { get; set; } 
    public DateTime UpdatedAt { get; set; }
    public bool IsActive { get; set; }
}