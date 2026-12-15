using F1Telemetry.Domain.Entities;

namespace F1Telemetry.Domain.Interfaces;

public interface IPitStopRepository
{
    Task<IEnumerable<PitStop>> GetPitStopsBySessionAsync(int sessionKey);
}
