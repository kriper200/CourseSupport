namespace CourseSupport.Models;

public class Ticket
{
    public long Id { get; set; }

    public long PlayerId { get; set; }
    public Player Player { get; set; } = null!;

    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    
    public ICollection<TicketMessage> Messages { get; set; }
        = new List<TicketMessage>();
    
    public long? AssignedSupportId { get; set; }
    
    public Player? AssignedSupport { get; set; }
    
    public long? MatchId { get; set; }
    
}