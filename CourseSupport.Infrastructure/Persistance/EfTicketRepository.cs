using CourseSupport.Application.Abstractions;
using CourseSupport.Data;
using CourseSupport.Models;
using Microsoft.EntityFrameworkCore;

namespace CourseSupport.Infrastructure.Persistence;

public class EfTicketRepository : ITicketRepository
{
    private readonly IDbContextFactory<AppDbContext> _dbFactory;

    public EfTicketRepository(IDbContextFactory<AppDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task AddAsync(Ticket ticket)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();

        db.Tickets.Add(ticket);
        await db.SaveChangesAsync();
    }
    
    public async Task<List<Ticket>> GetByPlayerIdAsync(long playerId)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();

        var tickets = await (
            from ticket in db.Tickets.AsNoTracking()
            where ticket.PlayerId == playerId
            orderby ticket.CreatedAtUtc descending
            select ticket
        ).ToListAsync();

        return tickets;
    }
    
    public async Task<Ticket?> GetByIdAsync(long ticketId)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();

        var ticket = await (
            from item in db.Tickets.AsNoTracking()
            where item.Id == ticketId
            select item
        ).FirstOrDefaultAsync();

        return ticket;
    }
    
    public async Task AddMessageAsync(TicketMessage message)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();

        db.TicketMessages.Add(message);
        await db.SaveChangesAsync();
    }

    public async Task<List<TicketMessage>> GetMessagesByTicketIdAsync(long ticketId)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();

        var messages = await (
            from message in db.TicketMessages.AsNoTracking()
            where message.TicketId == ticketId
            orderby message.CreatedAtUtc
            select message
        ).ToListAsync();

        return messages;
    }
    
    public async Task<int> CountActiveBySupportIdAsync(long supportId)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();

        return await (
            from ticket in db.Tickets
            where ticket.AssignedSupportId == supportId
                  && ticket.Status != TicketStatus.Closed
            select ticket
        ).CountAsync();
    }

    public async Task UpdateAsync(Ticket ticket)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();

        db.Entry(ticket).State = EntityState.Modified;
        await db.SaveChangesAsync();
    }
    
    public async Task<List<Ticket>> GetUnassignedOpenAsync()
    {
        await using var db = await _dbFactory.CreateDbContextAsync();

        var tickets = await (
            from ticket in db.Tickets.AsNoTracking()
            where ticket.Status == TicketStatus.Open
                  && ticket.AssignedSupportId == null
            orderby ticket.CreatedAtUtc
            select ticket
        ).ToListAsync();

        return tickets;
    }
    
    public async Task<List<Ticket>> GetActiveBySupportIdAsync(long supportId)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();

        var tickets = await (
            from ticket in db.Tickets.AsNoTracking()
            where ticket.AssignedSupportId == supportId
                  && ticket.Status != TicketStatus.Closed
            orderby ticket.CreatedAtUtc
            select ticket
        ).ToListAsync();

        return tickets;
    }
}