using System.ComponentModel.DataAnnotations;

namespace Web.Models.Pages;

public class UpdateProfileViewModel
{
    [MaxLength(50)]
    public string? Nick { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    [Phone]
    public string? PhoneNumber { get; set; }

    [Url]
    [MaxLength(1000)]
    public string? Avatar { get; set; }
}
