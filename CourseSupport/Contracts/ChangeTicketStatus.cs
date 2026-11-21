using System.ComponentModel.DataAnnotations;

namespace CourseSupport.Contracts;

public class ChangeTicketStatusRequest
{
    [Range(1, long.MaxValue)]
    public long SupportId { get; set; }

    [Required]
    public string Status { get; set; } = string.Empty;
}