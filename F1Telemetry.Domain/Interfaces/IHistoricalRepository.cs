using F1Telemetry.Domain.Entities;

namespace F1Telemetry.Domain.Interfaces;

public interface IHistoricalRepository
{
    Task<IEnumerable<Season>> GetSeasonsWithGrandPrixesAsync();
    Task<IEnumerable<Session>> GetSessionsByGrandPrixAsync(int meetingKey);
    Task<bool> SeedInitialDataAsync();
}
