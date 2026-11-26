using System.ComponentModel.DataAnnotations;

namespace CourseSupport.Contracts;

public class ChangeTicketStatusRequest
{
    [Required]
    public string Status { get; set; } = string.Empty;
}