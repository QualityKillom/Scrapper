using Microsoft.AspNetCore.Identity;

namespace Web.Identity.Entities;

public class WebUser : IdentityUser<Guid>
{
    public string? ProfileName { get; set; }
    public string? Avatar { get; set; }
    public string? Description { get; set; }
    public int CountComment { get; set; } // Или лучше отдельная сущность для комментариев
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;
}