using CourseSupport.Application.DTOs;

namespace CourseSupport.Application.Abstractions;

public interface IOpenDotaClient
{
    Task<List<PlayerMatchDto>> GetRecentMatchesAsync(long accountId);
    Task<OpenDotaMatchDetailsDto?> GetMatchDetailsAsync(long matchId);
}