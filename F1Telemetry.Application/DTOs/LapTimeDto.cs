using F1Telemetry.Domain.Entities;

namespace F1Telemetry.Application.DTOs;

public record DriverDto(
    int DriverNumber,
    string FullName,
    string TeamName,
    string? NameAcronym = null,
    string? TeamColor = null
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
    public static DriverDto ToDto(this Driver driver) => new(
        driver.DriverNumber,
        driver.FullName,
        driver.TeamName,
        driver.NameAcronym,
        driver.TeamColor
    );

    public static LapTimeDto ToDto(this LapTime lap) => new(
        lap.Id,
        lap.SessionKey,
        lap.DriverNumber,
        lap.LapNumber,
        lap.LapDurationMs,
        lap.TireCompound,
        lap.TireAge,
        lap.Driver?.ToDto()
    );
}
