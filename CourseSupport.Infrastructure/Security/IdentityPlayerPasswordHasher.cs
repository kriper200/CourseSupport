using CourseSupport.Application.Abstractions;
using CourseSupport.Models;
using Microsoft.AspNetCore.Identity;

namespace CourseSupport.Infrastructure.Security;

public class IdentityPlayerPasswordHasher : IPlayerPasswordHasher
{
    private readonly PasswordHasher<Player> _hasher = new();

    public string HashPassword(Player player, string password)
    {
        return _hasher.HashPassword(player, password);
    }

    public bool VerifyPassword(
        Player player,
        string passwordHash,
        string password)
    {
        var result = _hasher.VerifyHashedPassword(
            player,
            passwordHash,
            password);

        return result != PasswordVerificationResult.Failed;
    }
}