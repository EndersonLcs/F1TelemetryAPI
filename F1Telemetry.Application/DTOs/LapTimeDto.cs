using F1Telemetry.Domain.Entities;

namespace F1Telemetry.Application.DTOs;

public record DriverDto(
    int DriverNumber,
    string FullName,
    string TeamName
);

public record LapTimeDto(
    Guid Id,
    int SessionKey,
    int DriverNumber,
    int LapNumber,
    double LapDurationMs,
    string? TireCompound,
    int? TireAge,
    DriverDto? Driver
);

public static class LapTimeMappings
{
    public static LapTimeDto ToDto(this LapTime lap) => new(
        lap.Id,
        lap.SessionKey,
        lap.DriverNumber,
        lap.LapNumber,
        lap.LapDurationMs,
        lap.TireCompound,
        lap.TireAge,
        lap.Driver is null
            ? null
            : new DriverDto(lap.Driver.DriverNumber, lap.Driver.FullName, lap.Driver.TeamName)
    );
}
