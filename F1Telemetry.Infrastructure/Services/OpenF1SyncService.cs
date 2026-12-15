using F1Telemetry.Application.DTOs;
using F1Telemetry.Application.Interfaces;
using F1Telemetry.Domain.Entities;
using F1Telemetry.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace F1Telemetry.Infrastructure.Services;

public class OpenF1SyncService : IOpenF1SyncService
{
    private readonly F1TelemetryDbContext _context;
    private readonly IOpenF1Client _openF1Client;
    private readonly ILogger<OpenF1SyncService> _logger;

    public OpenF1SyncService(
        F1TelemetryDbContext context,
        IOpenF1Client openF1Client,
        ILogger<OpenF1SyncService> logger)
    {
        _context = context;
        _openF1Client = openF1Client;
        _logger = logger;
    }

    public async Task<SeasonSyncResultDto> SyncSeasonAsync(int year, CancellationToken ct = default)
    {
        var meetings = await _openF1Client.GetMeetingsAsync(year, ct);
        if (meetings.Count == 0)
        {
            return new SeasonSyncResultDto(year, 0, 0);
        }

        var sessions = await _openF1Client.GetSessionsByYearAsync(year, ct);

        // 1. Garante Season
        var season = await _context.Seasons.FindAsync(new object[] { year }, ct);
        if (season == null)
        {
            _context.Seasons.Add(new Season { Year = year });
        }

        // 2. Upsert GrandPrixes com RoundNumber cronológico (Pre-Season Testing = 0, GPs = 1..N)
        var orderedMeetings = meetings.OrderBy(m => m.DateStart).ToList();
        var existingGpKeys = await _context.GrandPrixes
            .Where(g => g.SeasonYear == year)
            .ToDictionaryAsync(g => g.MeetingKey, ct);

        int roundCounter = 0;
        var validMeetingKeys = new HashSet<int>();

        foreach (var meeting in orderedMeetings)
        {
            bool isTesting = meeting.MeetingName.Contains("Testing", StringComparison.OrdinalIgnoreCase);
            int roundNumber = isTesting ? 0 : ++roundCounter;
            validMeetingKeys.Add(meeting.MeetingKey);

            if (existingGpKeys.TryGetValue(meeting.MeetingKey, out var existingGp))
            {
                existingGp.RoundNumber = roundNumber;
                existingGp.CountryName = meeting.CountryName;
                existingGp.CircuitShortName = meeting.CircuitShortName;
            }
            else
            {
                var gp = new GrandPrix
                {
                    MeetingKey = meeting.MeetingKey,
                    SeasonYear = year,
                    RoundNumber = roundNumber,
                    CountryName = meeting.CountryName,
                    CircuitShortName = meeting.CircuitShortName
                };
                _context.GrandPrixes.Add(gp);
                existingGpKeys[gp.MeetingKey] = gp;
            }
        }

        await _context.SaveChangesAsync(ct);

        // 3. Upsert Sessions pertencentes aos Meetings válidos
        var existingSessions = await _context.Sessions
            .Where(s => validMeetingKeys.Contains(s.MeetingKey))
            .ToDictionaryAsync(s => s.SessionKey, ct);

        int syncedSessions = 0;
        foreach (var session in sessions.Where(s => validMeetingKeys.Contains(s.MeetingKey)))
        {
            if (existingSessions.TryGetValue(session.SessionKey, out var existingSession))
            {
                existingSession.SessionName = session.SessionName;
                existingSession.DateStart = DateTime.SpecifyKind(session.DateStart, DateTimeKind.Utc);
            }
            else
            {
                var entity = new Session
                {
                    SessionKey = session.SessionKey,
                    MeetingKey = session.MeetingKey,
                    SessionName = session.SessionName,
                    DateStart = DateTime.SpecifyKind(session.DateStart, DateTimeKind.Utc)
                };
                _context.Sessions.Add(entity);
                existingSessions[entity.SessionKey] = entity;
            }
            syncedSessions++;
        }

        await _context.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Temporada {Year} sincronizada da OpenF1: {GPs} GPs e {Sessions} sessões.",
            year, orderedMeetings.Count, syncedSessions);

        return new SeasonSyncResultDto(year, orderedMeetings.Count, syncedSessions);
    }

    public async Task<SessionSyncResultDto?> SyncSessionTelemetryAsync(int sessionKey, CancellationToken ct = default)
    {
        var sessionExists = await _context.Sessions.AnyAsync(s => s.SessionKey == sessionKey, ct);
        if (!sessionExists)
        {
            return null;
        }

        // Chamadas sequenciais para respeitar o rate-limit gratuito da OpenF1
        var openF1Drivers = await _openF1Client.GetDriversAsync(sessionKey, ct);
        var openF1Laps = await _openF1Client.GetLapsAsync(sessionKey, ct);
        var openF1Stints = await _openF1Client.GetStintsAsync(sessionKey, ct);
        var openF1Pits = await _openF1Client.GetPitStopsAsync(sessionKey, ct);
        var openF1RaceControl = await _openF1Client.GetRaceControlEventsAsync(sessionKey, ct);

        // 1. Upsert de Pilotos (garantindo FK para qualquer piloto referenciado em voltas ou pit stops)
        var allDriverNumbers = openF1Drivers.Select(d => d.DriverNumber)
            .Concat(openF1Laps.Select(l => l.DriverNumber))
            .Concat(openF1Pits.Select(p => p.DriverNumber))
            .Distinct()
            .ToList();

        var existingDrivers = await _context.Drivers
            .Where(d => allDriverNumbers.Contains(d.DriverNumber))
            .ToDictionaryAsync(d => d.DriverNumber, ct);

        var openF1DriverMap = openF1Drivers.ToDictionary(d => d.DriverNumber);

        foreach (int number in allDriverNumbers)
        {
            openF1DriverMap.TryGetValue(number, out var info);

            if (existingDrivers.TryGetValue(number, out var existing))
            {
                if (info != null)
                {
                    existing.FullName = info.FullName;
                    existing.TeamName = info.TeamName;
                    existing.NameAcronym = info.NameAcronym ?? existing.NameAcronym;
                    existing.TeamColor = info.TeamColor ?? existing.TeamColor;
                }
            }
            else
            {
                var driver = new Driver
                {
                    DriverNumber = number,
                    FullName = info?.FullName ?? $"Driver #{number}",
                    TeamName = info?.TeamName ?? "Unknown Team",
                    NameAcronym = info?.NameAcronym,
                    TeamColor = info?.TeamColor
                };
                _context.Drivers.Add(driver);
                existingDrivers[number] = driver;
            }
        }

        // 2. Agrupa Stints por piloto para enriquecer voltas com composto e idade do pneu
        var stintsByDriver = openF1Stints
            .GroupBy(s => s.DriverNumber)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(s => s.StintNumber).ToList());

        // 3. Re-sincronização idempotente de Voltas, Pit Stops e Direção de Prova da sessão
        var oldLaps = await _context.LapTimes.Where(l => l.SessionKey == sessionKey).ToListAsync(ct);
        var oldPits = await _context.PitStops.Where(p => p.SessionKey == sessionKey).ToListAsync(ct);
        var oldEvents = await _context.RaceControlEvents.Where(r => r.SessionKey == sessionKey).ToListAsync(ct);

        _context.LapTimes.RemoveRange(oldLaps);
        _context.PitStops.RemoveRange(oldPits);
        _context.RaceControlEvents.RemoveRange(oldEvents);

        var newLaps = new List<LapTime>();
        foreach (var lap in openF1Laps.Where(l => l.LapDurationSeconds is > 0))
        {
            string? compound = null;
            int? tireAge = null;

            if (stintsByDriver.TryGetValue(lap.DriverNumber, out var driverStints))
            {
                var stint = driverStints.FirstOrDefault(s =>
                    (s.LapStart == null || lap.LapNumber >= s.LapStart) &&
                    (s.LapEnd == null || lap.LapNumber <= s.LapEnd));

                if (stint != null)
                {
                    compound = stint.Compound;
                    int baseAge = stint.TyreAgeAtStart ?? 0;
                    int lapsInStint = stint.LapStart.HasValue ? Math.Max(0, lap.LapNumber - stint.LapStart.Value) : 0;
                    tireAge = baseAge + lapsInStint;
                }
            }

            newLaps.Add(new LapTime
            {
                Id = Guid.NewGuid(),
                SessionKey = sessionKey,
                DriverNumber = lap.DriverNumber,
                LapNumber = lap.LapNumber,
                LapDurationMs = Math.Round(lap.LapDurationSeconds!.Value * 1000, 3),
                TireCompound = compound,
                TireAge = tireAge
            });
        }

        var newPits = openF1Pits
            .Where(p => p.PitDurationSeconds is > 0)
            .Select(p => new PitStop
            {
                Id = Guid.NewGuid(),
                SessionKey = sessionKey,
                DriverNumber = p.DriverNumber,
                LapNumber = p.LapNumber,
                PitDurationMs = Math.Round(p.PitDurationSeconds!.Value * 1000, 3)
            })
            .ToList();

        var newEvents = openF1RaceControl
            .Select(r => new RaceControlEvent
            {
                Id = Guid.NewGuid(),
                SessionKey = sessionKey,
                Date = DateTime.SpecifyKind(r.Date, DateTimeKind.Utc),
                LapNumber = r.LapNumber,
                Category = r.Category,
                Flag = r.Flag,
                Scope = r.Scope,
                DriverNumber = r.DriverNumber,
                Message = r.Message
            })
            .ToList();

        _context.LapTimes.AddRange(newLaps);
        _context.PitStops.AddRange(newPits);
        _context.RaceControlEvents.AddRange(newEvents);

        await _context.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Sessão {SessionKey} sincronizada da OpenF1: {Drivers} pilotos, {Laps} voltas, {Pits} pit stops, {Events} eventos de direção de prova.",
            sessionKey, allDriverNumbers.Count, newLaps.Count, newPits.Count, newEvents.Count);

        return new SessionSyncResultDto(
            sessionKey,
            allDriverNumbers.Count,
            newLaps.Count,
            newPits.Count,
            newEvents.Count);
    }
}
