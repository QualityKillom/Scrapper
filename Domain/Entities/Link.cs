namespace Domain.Entities;

public class Link
{
    public Guid Id { get; set; }
    public string SiteName { get; set; }
    public string Url { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool IsActive { get; set; }
}