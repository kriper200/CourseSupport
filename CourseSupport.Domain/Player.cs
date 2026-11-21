
namespace CourseSupport.Models;

public class Player
{
    public long Id { get; set; }
    public string Nickname { get; set; } = string.Empty;
    public string Email { get; set; }  = string.Empty;
    public string PasswordHash { get; set; }  = string.Empty;
    public long? SteamAccountId { get; set; }

    public PlayerRole Role { get; set; } = PlayerRole.Player;
}