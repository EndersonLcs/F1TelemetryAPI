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

        var drivers = new[]
        {
            new Driver { DriverNumber = 1, FullName = "Max Verstappen", TeamName = "Red Bull Racing" },
            new Driver { DriverNumber = 4, FullName = "Lando Norris", TeamName = "McLaren" },
            new Driver { DriverNumber = 16, FullName = "Charles Leclerc", TeamName = "Ferrari" },
            new Driver { DriverNumber = 44, FullName = "Lewis Hamilton", TeamName = "Mercedes" },
            new Driver { DriverNumber = 81, FullName = "Oscar Piastri", TeamName = "McLaren" },
            new Driver { DriverNumber = 63, FullName = "George Russell", TeamName = "Mercedes" },
            new Driver { DriverNumber = 55, FullName = "Carlos Sainz", TeamName = "Ferrari" },
            new Driver { DriverNumber = 14, FullName = "Fernando Alonso", TeamName = "Aston Martin" },
            new Driver { DriverNumber = 11, FullName = "Sergio Perez", TeamName = "Red Bull Racing" },
            new Driver { DriverNumber = 22, FullName = "Yuki Tsunoda", TeamName = "RB" }
        };

        var sampleLaps = new[]
        {
            new LapTime { Id = Guid.NewGuid(), SessionKey = 9158, DriverNumber = 1, LapNumber = 1, LapDurationMs = 71842, TireCompound = "SOFT", TireAge = 1 },
            new LapTime { Id = Guid.NewGuid(), SessionKey = 9158, DriverNumber = 4, LapNumber = 1, LapDurationMs = 71985, TireCompound = "SOFT", TireAge = 1 },
            new LapTime { Id = Guid.NewGuid(), SessionKey = 9158, DriverNumber = 16, LapNumber = 1, LapDurationMs = 72110, TireCompound = "MEDIUM", TireAge = 2 },
            new LapTime { Id = Guid.NewGuid(), SessionKey = 9158, DriverNumber = 44, LapNumber = 1, LapDurationMs = 72290, TireCompound = "MEDIUM", TireAge = 2 },
            new LapTime { Id = Guid.NewGuid(), SessionKey = 9158, DriverNumber = 81, LapNumber = 1, LapDurationMs = 72355, TireCompound = "SOFT", TireAge = 1 },
            new LapTime { Id = Guid.NewGuid(), SessionKey = 9158, DriverNumber = 1, LapNumber = 2, LapDurationMs = 71512, TireCompound = "SOFT", TireAge = 2 },
            new LapTime { Id = Guid.NewGuid(), SessionKey = 9158, DriverNumber = 4, LapNumber = 2, LapDurationMs = 71648, TireCompound = "SOFT", TireAge = 2 },
            new LapTime { Id = Guid.NewGuid(), SessionKey = 9158, DriverNumber = 44, LapNumber = 2, LapDurationMs = 71790, TireCompound = "SOFT", TireAge = 1 },
            new LapTime { Id = Guid.NewGuid(), SessionKey = 9158, DriverNumber = 16, LapNumber = 2, LapDurationMs = 71904, TireCompound = "MEDIUM", TireAge = 3 },
            new LapTime { Id = Guid.NewGuid(), SessionKey = 9158, DriverNumber = 63, LapNumber = 1, LapDurationMs = 72480, TireCompound = "HARD", TireAge = 4 }
        };

        _context.Seasons.Add(season);
        _context.GrandPrixes.Add(gp);
        _context.Sessions.Add(session);
        _context.Drivers.AddRange(drivers);
        _context.LapTimes.AddRange(sampleLaps);

        await _context.SaveChangesAsync();
        return true;
    }
}
