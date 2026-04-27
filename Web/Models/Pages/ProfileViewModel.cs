namespace Web.Models.Pages;

public class ProfileViewModel
{
    public Guid Id { get; set; }
    public string? Nick { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Avatar { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool HasGoogleLogin { get; set; }
    public bool GoogleConfigured { get; set; }
    public string? JwtToken { get; set; }
}
