using CourseSupport.Application.Abstractions;
using CourseSupport.Data;
using CourseSupport.Models;
using Microsoft.EntityFrameworkCore;

namespace CourseSupport.Infrastructure.Persistence;

public class EfPlayerRepository : IPlayerRepository
{
    private readonly AppDbContext _db;

    public EfPlayerRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Player?> GetByEmailAsync(string email)
    {
        return await (
            from player in _db.Players
            where player.Email == email
            select player
        ).FirstOrDefaultAsync();
    }

    public async Task AddAsync(Player player)
    {
        await _db.Players.AddAsync(player);
        await _db.SaveChangesAsync();
    }
    
    public async Task<Player?> GetByIdAsync(long playerId)
    {
        return await (
            from player in _db.Players.AsNoTracking()
            where player.Id == playerId
            select player
        ).FirstOrDefaultAsync();
    }

    public async Task<List<Player>> GetSupportPlayersAsync()
    {
        return await (
            from player in _db.Players.AsNoTracking()
            where player.Role == PlayerRole.Support
            orderby player.Id
            select player
        ).ToListAsync();
    }

    public async Task<bool> SetRoleAsync(long playerId, PlayerRole role)
    {
        var player = await _db.Players.FirstOrDefaultAsync(
            player => player.Id == playerId);

        if (player is null)
        {
            return false;
        }

        player.Role = role;
        await _db.SaveChangesAsync();
        return true;
    }
}
