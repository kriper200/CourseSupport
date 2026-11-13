namespace CourseSupport.Components.Pages;
using System.ComponentModel.DataAnnotations;
public class registerForm
{
    [Required]
    [StringLength(20, MinimumLength = 3)]
    public string? Name { get; set; }
    [Required]
    [StringLength(20, MinimumLength = 8)]
    public string? Password { get; set; }
    [Required]
    [EmailAddress]
    public string? Email { get; set; }
}