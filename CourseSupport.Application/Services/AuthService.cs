using CourseSupport.Application.Abstractions;
using CourseSupport.Models;

namespace CourseSupport.Application.Services;

public class AuthService
{
    private readonly IPlayerRepository _players;
    private readonly IPlayerPasswordHasher _passwordHasher;

    public AuthService(
        IPlayerRepository players,
        IPlayerPasswordHasher passwordHasher)
    {
        _players = players;
        _passwordHasher = passwordHasher;
    }

    public async Task<Player?> RegisterAsync(
        string nickname,
        string email,
        string password,
        long? steamId)
    {
        email = email.Trim().ToLowerInvariant();

        var existingPlayer = await _players.GetByEmailAsync(email);

        if (existingPlayer is not null)
        {
            return null;
        }

        var player = new Player
        {
            Nickname = nickname.Trim(),
            Email = email,
            SteamAccountId =  steamId
        };

        player.PasswordHash = _passwordHasher.HashPassword(player, password);

        await _players.AddAsync(player);

        return player;
    }

    public async Task<Player?> LoginAsync(string email, string password)
    {
        email = email.Trim().ToLowerInvariant();

        var player = await _players.GetByEmailAsync(email);

        if (player is null)
        {
            return null;
        }

        bool passwordIsCorrect = _passwordHasher.VerifyPassword(
            player,
            player.PasswordHash,
            password);

        if (!passwordIsCorrect)
        {
            return null;
        }

        return player;
    }
}