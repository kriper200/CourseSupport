using System.ComponentModel.DataAnnotations;

namespace CourseSupport.Contracts;

public class CreateTicketRequest
{
    [Required]
    [StringLength(100, MinimumLength = 3)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    [StringLength(2000, MinimumLength = 5)]
    public string Description { get; set; } = string.Empty;
    
    [Range(1, long.MaxValue)]
    public long? MatchId { get; set; }
}