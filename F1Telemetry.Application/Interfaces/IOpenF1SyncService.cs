using F1Telemetry.Application.DTOs;

namespace F1Telemetry.Application.Interfaces;

public interface IOpenF1SyncService
{
    Task<SeasonSyncResultDto> SyncSeasonAsync(int year, CancellationToken ct = default);
    Task<SessionSyncResultDto?> SyncSessionTelemetryAsync(int sessionKey, CancellationToken ct = default);
}
