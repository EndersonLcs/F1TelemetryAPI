using F1Telemetry.Domain.Entities;
using F1Telemetry.Domain.Interfaces;
using F1Telemetry.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace F1Telemetry.Infrastructure.Repositories;

public class PitStopRepository : IPitStopRepository
{
    private readonly F1TelemetryDbContext _context;

    public PitStopRepository(F1TelemetryDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<PitStop>> GetPitStopsBySessionAsync(int sessionKey)
    {
        return await _context.PitStops
            .Include(p => p.Driver)
            .Where(p => p.SessionKey == sessionKey)
            .OrderBy(p => p.LapNumber)
            .ThenBy(p => p.PitDurationMs)
            .AsNoTracking()
            .ToListAsync();
    }
}
