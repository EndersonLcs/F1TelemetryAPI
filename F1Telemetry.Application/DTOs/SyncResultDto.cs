namespace F1Telemetry.Application.DTOs;

public record SeasonSyncResultDto(
    int Year,
    int GrandPrixesSynced,
    int SessionsSynced
);

public record SessionSyncResultDto(
    int SessionKey,
    int DriversSynced,
    int LapsSynced,
    int PitStopsSynced,
    int RaceControlEventsSynced
);
