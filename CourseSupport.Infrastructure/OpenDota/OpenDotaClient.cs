using System.Net.Http.Json;
using System.Text.Json;
using CourseSupport.Application.Abstractions;
using CourseSupport.Application.DTOs;

namespace CourseSupport.Infrastructure.OpenDota;

public class OpenDotaClient : IOpenDotaClient
{
    private readonly HttpClient _httpClient;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true
    };

    public OpenDotaClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<PlayerMatchDto>> GetRecentMatchesAsync(long accountId)
    {
        var matches = await _httpClient.GetFromJsonAsync<List<PlayerMatchDto>>(
            $"players/{accountId}/matches?limit=20",
            JsonOptions);

        return matches ?? new List<PlayerMatchDto>();
    }

    public Task<OpenDotaMatchDetailsDto?> GetMatchDetailsAsync(long matchId)
    {
        return _httpClient.GetFromJsonAsync<OpenDotaMatchDetailsDto>(
            $"matches/{matchId}",
            JsonOptions);
    }
}