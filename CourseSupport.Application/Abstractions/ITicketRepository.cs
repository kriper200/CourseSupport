using CourseSupport.Models;

namespace CourseSupport.Application.Abstractions;

public interface ITicketRepository
{
    Task AddAsync(Ticket ticket);
    Task<List<Ticket>> GetByPlayerIdAsync(long playerId);
    Task<Ticket?> GetByIdAsync(long ticketId);
    
    Task AddMessageAsync(TicketMessage message);
    Task<List<TicketMessage>> GetMessagesByTicketIdAsync(long ticketId);
    
    Task<int> CountActiveBySupportIdAsync(long supportId);
    Task UpdateAsync(Ticket ticket);
    
    Task<List<Ticket>> GetUnassignedOpenAsync();
    Task<List<Ticket>> GetActiveBySupportIdAsync(long supportId);
    
}