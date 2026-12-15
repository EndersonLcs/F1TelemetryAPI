using F1Telemetry.Domain.Entities;

namespace F1Telemetry.Application.DTOs;

public record PitStopDto(
    Guid Id,
    int SessionKey,
    int DriverNumber,
    int LapNumber,
    double PitDurationMs,
    DriverDto? Driver
);

public static class PitStopMappings
{
    public static PitStopDto ToDto(this PitStop pitStop) => new(
        pitStop.Id,
        pitStop.SessionKey,
        pitStop.DriverNumber,
        pitStop.LapNumber,
        pitStop.PitDurationMs,
        pitStop.Driver?.ToDto()
    );
}
