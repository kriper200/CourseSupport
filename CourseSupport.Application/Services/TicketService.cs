using CourseSupport.Application.Abstractions;
using CourseSupport.Models;

namespace CourseSupport.Application.Services;

public class TicketService
{
    private readonly ITicketRepository _ticketRepository;

    public TicketService(ITicketRepository ticketRepository)
    {
        _ticketRepository = ticketRepository;
    }

    public async Task<Ticket> CreateAsync(
        long playerId,
        string subject,
        string description)
    {
        var ticket = new Ticket
        {
            PlayerId = playerId,
            Subject = subject.Trim(),
            Description = description.Trim(),
            Status = TicketStatus.Open,
            CreatedAtUtc = DateTime.UtcNow
        };

        await _ticketRepository.AddAsync(ticket);

        return ticket;
    }
    
    public Task<List<Ticket>> GetByPlayerIdAsync(long playerId)
    {
        return _ticketRepository.GetByPlayerIdAsync(playerId);
    }

    public Task<Ticket?> GetByIdAsync(long ticketId)
    {
        return _ticketRepository.GetByIdAsync(ticketId);
    }
}