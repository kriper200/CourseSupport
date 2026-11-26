using System.ComponentModel.DataAnnotations;

namespace CourseSupport.Contracts;

public class SendTicketMessageRequest
{
    
    [Required]
    [StringLength(2000, MinimumLength = 1)]
    public string Content { get; set; } = string.Empty;
}