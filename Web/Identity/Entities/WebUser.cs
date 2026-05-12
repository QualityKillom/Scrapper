using Microsoft.AspNetCore.Identity;

namespace Web.Identity.Entities;

public class WebUser : IdentityUser<Guid>
{
    public string? Nick { get; set; }
    public string? Avatar { get; set; }
    public string? Description { get; set; }
    public string? AccentColor { get; set; }   // hex, e.g. "#00f5a0"
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
}