using System.ComponentModel.DataAnnotations;

namespace CourseSupport.Contracts;

public class SendTicketMessageRequest
{
    [Range(1, long.MaxValue)]
    public long SenderId { get; set; }

    [Required]
    [StringLength(2000, MinimumLength = 1)]
    public string Content { get; set; } = string.Empty;
}