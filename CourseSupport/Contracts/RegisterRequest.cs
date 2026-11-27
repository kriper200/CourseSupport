using System.ComponentModel.DataAnnotations;

namespace CourseSupport.Contracts;

public class RegisterRequest
{
    [Required]
    [StringLength(20, MinimumLength = 3)]
    public string Nickname { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
    
    [Range(1, long.MaxValue)]
    public long? SteamAccountId { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;
}