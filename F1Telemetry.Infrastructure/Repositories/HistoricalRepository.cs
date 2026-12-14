using F1Telemetry.Domain.Entities;
using F1Telemetry.Domain.Interfaces;
using F1Telemetry.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace F1Telemetry.Infrastructure.Repositories;

public class HistoricalRepository : IHistoricalRepository
{
    private readonly F1TelemetryDbContext _context;

    public HistoricalRepository(F1TelemetryDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<Season>> GetSeasonsWithGrandPrixesAsync()
    {
        return await _context.Seasons
            .Include(s => s.GrandPrixes.OrderBy(g => g.RoundNumber))
            .OrderByDescending(s => s.Year)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<IEnumerable<Session>> GetSessionsByGrandPrixAsync(int meetingKey)
    {
        return await _context.Sessions
            .Where(s => s.MeetingKey == meetingKey)
            .OrderBy(s => s.DateStart)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task<bool> SeedInitialDataAsync()
    {
        if (await _context.Seasons.AnyAsync())
            return false;

        var season = new Season { Year = 2024 };

        var gp = new GrandPrix
        {
            MeetingKey = 1234,
            SeasonYear = 2024,
            RoundNumber = 21,
            CountryName = "Brazil",
            CircuitShortName = "Interlagos"
        };

        var session = new Session
        {
            SessionKey = 9158,
            MeetingKey = 1234,
            SessionName = "Practice 1",
            DateStart = DateTime.UtcNow
        };

        var driver = new Driver
        {
            DriverNumber = 44,
            FullName = "Lewis Hamilton",
            TeamName = "Mercedes"
        };

        _context.Seasons.Add(season);
        _context.GrandPrixes.Add(gp);
        _context.Sessions.Add(session);
        _context.Drivers.Add(driver);

        await _context.SaveChangesAsync();
        return true;
    }
}
