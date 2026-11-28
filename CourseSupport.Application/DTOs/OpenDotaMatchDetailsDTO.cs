namespace CourseSupport.Application.DTOs;

public class OpenDotaMatchDetailsDto
{
    public long MatchId { get; set; }
    public int Duration { get; set; }
    public List<MatchParticipantDto> Players { get; set; } = new();
}

public class MatchParticipantDto
{
    public long? AccountId { get; set; }
    public int HeroId { get; set; }
    public int Kills { get; set; }
    public int Deaths { get; set; }
    public int Assists { get; set; }
}