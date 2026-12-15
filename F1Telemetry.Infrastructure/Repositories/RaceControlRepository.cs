using F1Telemetry.Domain.Entities;
using F1Telemetry.Domain.Interfaces;
using F1Telemetry.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace F1Telemetry.Infrastructure.Repositories;

public class RaceControlRepository : IRaceControlRepository
{
    private readonly F1TelemetryDbContext _context;

    public RaceControlRepository(F1TelemetryDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<RaceControlEvent>> GetEventsBySessionAsync(int sessionKey)
    {
        return await _context.RaceControlEvents
            .Where(r => r.SessionKey == sessionKey)
            .OrderByDescending(r => r.Date)
            .AsNoTracking()
            .ToListAsync();
    }
}
