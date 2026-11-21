using CourseSupport.Models;

namespace CourseSupport.Application.Abstractions;

public interface IPlayerRepository
{
    Task<Player?> GetByEmailAsync(string email);
    Task AddAsync(Player player);
    Task<Player?> GetByIdAsync(long playerId);
}