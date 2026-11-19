namespace CourseSupport.Services;

public class CurrentPlayer
{
    public long? PlayerId { get; private set; }
    public string? Nickname { get; private set; }

    public void SignIn(long playerId, string nickname)
    {
        PlayerId = playerId;
        Nickname = nickname;
    }
}