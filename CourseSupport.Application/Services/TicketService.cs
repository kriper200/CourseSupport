using CourseSupport.Application.Abstractions;
using CourseSupport.Models;

namespace CourseSupport.Application.Services;

public class TicketService
{
    private readonly ITicketRepository _ticketRepository;
    private readonly IPlayerRepository _playerRepository;
    private const int MaxTickets = 5;   

    public TicketService(ITicketRepository ticketRepository, IPlayerRepository playerRepository)
    {
        _ticketRepository = ticketRepository;
        _playerRepository = playerRepository;
    }

    public async Task<Ticket> CreateAsync(
        long playerId,
        string subject,
        string description,
        long? matchId)
    {
        var ticket = new Ticket
        {
            PlayerId = playerId,
            Subject = subject.Trim(),
            Description = description.Trim(),
            Status = TicketStatus.Open,
            CreatedAtUtc = DateTime.UtcNow,
            MatchId = matchId
        };

        var supportId = await FindAvailableSupportIdAsync();

        if (supportId is long availableSupportId)
        {
            ticket.AssignedSupportId = availableSupportId;
            ticket.Status = TicketStatus.InProgress;
        }

        await _ticketRepository.AddAsync(ticket);

        return ticket;
    }

    private async Task<long?> FindAvailableSupportIdAsync()
    {
        var supports = await _playerRepository.GetSupportPlayersAsync();
        long? selectedSupportId = null;
        var smallestActiveCount = MaxTickets;

        foreach (var support in supports)
        {
            var activeCount =
                await _ticketRepository.CountActiveBySupportIdAsync(support.Id);

            if (activeCount < smallestActiveCount)
            {
                selectedSupportId = support.Id;
                smallestActiveCount = activeCount;
            }
        }

        return selectedSupportId;
    }
    
    public Task<List<Ticket>> GetByPlayerIdAsync(long playerId)
    {
        return _ticketRepository.GetByPlayerIdAsync(playerId);
    }

    public Task<Ticket?> GetByIdAsync(long ticketId)
    {
        return _ticketRepository.GetByIdAsync(ticketId);
    }
    
    public async Task<TicketMessage?> AddMessageAsync(
        long ticketId,
        long senderId,
        string content)
    {
        var ticket = await _ticketRepository.GetByIdAsync(ticketId);

        if (ticket is null)
        {
            return null;
        }

        var message = new TicketMessage
        {
            TicketId = ticketId,
            SenderId = senderId,
            Content = content.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        await _ticketRepository.AddMessageAsync(message);

        if (ticket.Status == TicketStatus.WaitingForPlayer &&
            ticket.PlayerId == senderId)
        {
            var supportId = await FindAvailableSupportIdAsync();
            ticket.AssignedSupportId = supportId;
            ticket.Status = supportId is null
                ? TicketStatus.Open
                : TicketStatus.InProgress;

            await _ticketRepository.UpdateAsync(ticket);
        }

        return message;
    }

    public Task<List<TicketMessage>> GetMessagesByTicketIdAsync(long ticketId)
    {
        return _ticketRepository.GetMessagesByTicketIdAsync(ticketId);
    }
    
    public async Task<bool> ClaimTicketAsync(long ticketId, long supportId)
    {
        var support = await _playerRepository.GetByIdAsync(supportId);

        if (support is null || support.Role != PlayerRole.Support)
        {
            return false;
        }

        var ticket = await _ticketRepository.GetByIdAsync(ticketId);

        if (ticket is null || ticket.Status != TicketStatus.Open || ticket.AssignedSupportId is not null)
        {
            return false;
        }

        var activeCount =
            await _ticketRepository.CountActiveBySupportIdAsync(supportId);

        if (activeCount >= MaxTickets)
        {
            return false;
        }

        ticket.AssignedSupportId = supportId;
        ticket.Status = TicketStatus.InProgress;

        await _ticketRepository.UpdateAsync(ticket);

        return true;
    }
    
    public Task<List<Ticket>> GetUnassignedOpenAsync()
    {
        return _ticketRepository.GetUnassignedOpenAsync();
    }
    
    public async Task<bool> ChangeStatusAsync(long ticketId, long supportId, TicketStatus newStatus)
    {
        var support = await _playerRepository.GetByIdAsync(supportId);

        if (support is null || support.Role != PlayerRole.Support)
        {
            return false;
        }

        if (!Enum.IsDefined(typeof(TicketStatus), newStatus) ||
            newStatus == TicketStatus.Open)
        {
            return false;
        }

        var ticket = await _ticketRepository.GetByIdAsync(ticketId);

        if (ticket is null ||
            ticket.AssignedSupportId != supportId ||
            ticket.Status == TicketStatus.Closed)
        {
            return false;
        }

        ticket.Status = newStatus;

        if (newStatus == TicketStatus.WaitingForPlayer)
        {
            ticket.AssignedSupportId = null;
        }

        await _ticketRepository.UpdateAsync(ticket);

        return true;
    }
    
    public async Task<List<Ticket>?> GetActiveTicketsForSupportAsync(long supportId)
    {
        var support = await _playerRepository.GetByIdAsync(supportId);

        if (support is null || support.Role != PlayerRole.Support)
        {
            return null;
        }

        return await _ticketRepository.GetActiveBySupportIdAsync(supportId);
    }
}
