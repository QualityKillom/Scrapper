namespace Web.Models;

public class UserRoleRow
{
    public Guid Id { get; set; }
    public string Email { get; set; } = "";
    public string Nick  { get; set; } = "";
    public string? Avatar { get; set; }
    public List<string> Roles { get; set; } = new();
    public bool IsActive { get; set; }
}
