using System.ComponentModel.DataAnnotations;

namespace CourseSupport.Contracts;

public class ClaimTicketRequest
{
    [Range(1, long.MaxValue)]
    public long SupportId { get; set; }
}