using CourseSupport.Models;

namespace CourseSupport.Application.Abstractions;

public interface ITicketRepository
{
    Task AddAsync(Ticket ticket);
}