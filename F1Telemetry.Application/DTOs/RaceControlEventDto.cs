using F1Telemetry.Domain.Entities;

namespace F1Telemetry.Application.DTOs;

public record RaceControlEventDto(
    Guid Id,
    int SessionKey,
    DateTime Date,
    int? LapNumber,
    string Category,
    string? Flag,
    string? Scope,
    int? DriverNumber,
    string Message
);

public static class RaceControlMappings
{
    public static RaceControlEventDto ToDto(this RaceControlEvent ev) => new(
        ev.Id,
        ev.SessionKey,
        ev.Date,
        ev.LapNumber,
        ev.Category,
        ev.Flag,
        ev.Scope,
        ev.DriverNumber,
        ev.Message
    );
}
