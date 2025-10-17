namespace WebApplication1.Models.Pages;

public class LinkViewModel
{
    public Guid? Id { get; set; }
    public string SiteName { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string Setting { get; set; } = string.Empty;
    public string LinkType { get; set; } = "Default"; // "Default", "Case", "CPU", "GPU", и т.д.
    public bool IsActive { get; set; } = true;
}