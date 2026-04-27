using Microsoft.AspNetCore.Identity;

namespace WebApplication1.Identity.Entities;

public class WebRole : IdentityRole<Guid>
{
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
    public string Description { get; set; }
}