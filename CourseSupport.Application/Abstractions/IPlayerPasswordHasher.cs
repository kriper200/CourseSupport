using CourseSupport.Models;

namespace CourseSupport.Application.Abstractions;

public interface IPlayerPasswordHasher
{
    string HashPassword(Player player, string password);

    bool VerifyPassword(
        Player player,
        string passwordHash,
        string password);
}