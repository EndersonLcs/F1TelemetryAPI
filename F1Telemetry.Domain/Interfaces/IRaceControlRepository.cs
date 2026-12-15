using F1Telemetry.Domain.Entities;

namespace F1Telemetry.Domain.Interfaces;

public interface IRaceControlRepository
{
    Task<IEnumerable<RaceControlEvent>> GetEventsBySessionAsync(int sessionKey);
}
