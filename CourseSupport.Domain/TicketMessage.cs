namespace CourseSupport.Models;

public class TicketMessage
{
    public long Id { get; set; }

    public long TicketId { get; set; }
    public Ticket? Ticket { get; set; }

    public long SenderId { get; set; }
    public Player? Sender { get; set; }

    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
}