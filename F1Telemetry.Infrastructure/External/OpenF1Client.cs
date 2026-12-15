using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using F1Telemetry.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace F1Telemetry.Infrastructure.External;

public class OpenF1Client : IOpenF1Client
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<OpenF1Client> _logger;

    public OpenF1Client(HttpClient httpClient, ILogger<OpenF1Client> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<IReadOnlyList<OpenF1Meeting>> GetMeetingsAsync(int year, CancellationToken ct = default)
    {
        var raw = await GetListAsync<RawMeeting>($"meetings?year={year}", ct);
        return raw
            .Select(m => new OpenF1Meeting(
                m.MeetingKey,
                m.Year,
                m.CountryName ?? "Unknown",
                m.CircuitShortName ?? m.MeetingName ?? "Unknown",
                m.MeetingName ?? string.Empty,
                m.DateStart.UtcDateTime))
            .ToList();
    }

    public async Task<IReadOnlyList<OpenF1Session>> GetSessionsByYearAsync(int year, CancellationToken ct = default)
    {
        var raw = await GetListAsync<RawSession>($"sessions?year={year}", ct);
        return raw
            .Select(s => new OpenF1Session(
                s.SessionKey,
                s.MeetingKey,
                s.SessionName ?? "Session",
                s.DateStart.UtcDateTime))
            .ToList();
    }

    public async Task<IReadOnlyList<OpenF1Driver>> GetDriversAsync(int sessionKey, CancellationToken ct = default)
    {
        var raw = await GetListAsync<RawDriver>($"drivers?session_key={sessionKey}", ct);
        return raw
            .GroupBy(d => d.DriverNumber)
            .Select(g => g.First())
            .Select(d => new OpenF1Driver(
                d.DriverNumber,
                !string.IsNullOrWhiteSpace(d.FullName) ? d.FullName : $"Driver #{d.DriverNumber}",
                !string.IsNullOrWhiteSpace(d.TeamName) ? d.TeamName : "Unknown Team",
                d.NameAcronym,
                d.TeamColour?.TrimStart('#')))
            .ToList();
    }

    public async Task<IReadOnlyList<OpenF1Lap>> GetLapsAsync(int sessionKey, CancellationToken ct = default)
    {
        var raw = await GetListAsync<RawLap>($"laps?session_key={sessionKey}", ct);
        return raw
            .Select(l => new OpenF1Lap(
                l.SessionKey,
                l.DriverNumber,
                l.LapNumber,
                l.LapDuration))
            .ToList();
    }

    public async Task<IReadOnlyList<OpenF1Stint>> GetStintsAsync(int sessionKey, CancellationToken ct = default)
    {
        var raw = await GetListAsync<RawStint>($"stints?session_key={sessionKey}", ct);
        return raw
            .Select(s => new OpenF1Stint(
                s.SessionKey,
                s.DriverNumber,
                s.StintNumber,
                s.LapStart,
                s.LapEnd,
                s.Compound,
                s.TyreAgeAtStart))
            .ToList();
    }

    public async Task<IReadOnlyList<OpenF1PitStop>> GetPitStopsAsync(int sessionKey, CancellationToken ct = default)
    {
        var raw = await GetListAsync<RawPit>($"pit?session_key={sessionKey}", ct);
        return raw
            .Select(p => new OpenF1PitStop(
                p.SessionKey,
                p.DriverNumber,
                p.LapNumber,
                p.PitDuration))
            .ToList();
    }

    public async Task<IReadOnlyList<OpenF1RaceControl>> GetRaceControlEventsAsync(int sessionKey, CancellationToken ct = default)
    {
        var raw = await GetListAsync<RawRaceControl>($"race_control?session_key={sessionKey}", ct);
        return raw
            .Where(r => !string.IsNullOrWhiteSpace(r.Message))
            .Select(r => new OpenF1RaceControl(
                r.SessionKey,
                r.Date.UtcDateTime,
                r.LapNumber,
                r.Category ?? "Other",
                r.Flag,
                r.Scope,
                r.DriverNumber,
                r.Message!))
            .ToList();
    }

    private async Task<List<T>> GetListAsync<T>(string relativeUri, CancellationToken ct)
    {
        using var response = await SendWithRateLimitRetryAsync(relativeUri, ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            _logger.LogInformation("OpenF1 retornou 404 (sem registros) para {Uri}.", relativeUri);
            return new List<T>();
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<T>>(cancellationToken: ct) ?? new List<T>();
    }

    private async Task<HttpResponseMessage> SendWithRateLimitRetryAsync(string relativeUri, CancellationToken ct)
    {
        var response = await _httpClient.GetAsync(relativeUri, ct);
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            response.Dispose();
            _logger.LogWarning("OpenF1 rate-limit (429) em {Uri}. Tentando novamente após breve pausa.", relativeUri);
            await Task.Delay(1200, ct);
            response = await _httpClient.GetAsync(relativeUri, ct);
        }

        return response;
    }

    private sealed class RawMeeting
    {
        [JsonPropertyName("meeting_key")] public int MeetingKey { get; set; }
        [JsonPropertyName("year")] public int Year { get; set; }
        [JsonPropertyName("country_name")] public string? CountryName { get; set; }
        [JsonPropertyName("circuit_short_name")] public string? CircuitShortName { get; set; }
        [JsonPropertyName("meeting_name")] public string? MeetingName { get; set; }
        [JsonPropertyName("date_start")] public DateTimeOffset DateStart { get; set; }
    }

    private sealed class RawSession
    {
        [JsonPropertyName("session_key")] public int SessionKey { get; set; }
        [JsonPropertyName("meeting_key")] public int MeetingKey { get; set; }
        [JsonPropertyName("session_name")] public string? SessionName { get; set; }
        [JsonPropertyName("date_start")] public DateTimeOffset DateStart { get; set; }
    }

    private sealed class RawDriver
    {
        [JsonPropertyName("driver_number")] public int DriverNumber { get; set; }
        [JsonPropertyName("full_name")] public string? FullName { get; set; }
        [JsonPropertyName("team_name")] public string? TeamName { get; set; }
        [JsonPropertyName("name_acronym")] public string? NameAcronym { get; set; }
        [JsonPropertyName("team_colour")] public string? TeamColour { get; set; }
    }

    private sealed class RawLap
    {
        [JsonPropertyName("session_key")] public int SessionKey { get; set; }
        [JsonPropertyName("driver_number")] public int DriverNumber { get; set; }
        [JsonPropertyName("lap_number")] public int LapNumber { get; set; }
        [JsonPropertyName("lap_duration")] public double? LapDuration { get; set; }
    }

    private sealed class RawStint
    {
        [JsonPropertyName("session_key")] public int SessionKey { get; set; }
        [JsonPropertyName("driver_number")] public int DriverNumber { get; set; }
        [JsonPropertyName("stint_number")] public int StintNumber { get; set; }
        [JsonPropertyName("lap_start")] public int? LapStart { get; set; }
        [JsonPropertyName("lap_end")] public int? LapEnd { get; set; }
        [JsonPropertyName("compound")] public string? Compound { get; set; }
        [JsonPropertyName("tyre_age_at_start")] public int? TyreAgeAtStart { get; set; }
    }

    private sealed class RawPit
    {
        [JsonPropertyName("session_key")] public int SessionKey { get; set; }
        [JsonPropertyName("driver_number")] public int DriverNumber { get; set; }
        [JsonPropertyName("lap_number")] public int LapNumber { get; set; }
        [JsonPropertyName("pit_duration")] public double? PitDuration { get; set; }
    }

    private sealed class RawRaceControl
    {
        [JsonPropertyName("session_key")] public int SessionKey { get; set; }
        [JsonPropertyName("date")] public DateTimeOffset Date { get; set; }
        [JsonPropertyName("lap_number")] public int? LapNumber { get; set; }
        [JsonPropertyName("category")] public string? Category { get; set; }
        [JsonPropertyName("flag")] public string? Flag { get; set; }
        [JsonPropertyName("scope")] public string? Scope { get; set; }
        [JsonPropertyName("driver_number")] public int? DriverNumber { get; set; }
        [JsonPropertyName("message")] public string? Message { get; set; }
    }
}
