namespace F1Telemetry.Application.Interfaces;

public record OpenF1Meeting(
    int MeetingKey,
    int Year,
    string CountryName,
    string CircuitShortName,
    string MeetingName,
    DateTime DateStart
);

public record OpenF1Session(
    int SessionKey,
    int MeetingKey,
    string SessionName,
    DateTime DateStart
);

public record OpenF1Driver(
    int DriverNumber,
    string FullName,
    string TeamName,
    string? NameAcronym,
    string? TeamColor
);

public record OpenF1Lap(
    int SessionKey,
    int DriverNumber,
    int LapNumber,
    double? LapDurationSeconds
);

public record OpenF1Stint(
    int SessionKey,
    int DriverNumber,
    int StintNumber,
    int? LapStart,
    int? LapEnd,
    string? Compound,
    int? TyreAgeAtStart
);

public record OpenF1PitStop(
    int SessionKey,
    int DriverNumber,
    int LapNumber,
    double? PitDurationSeconds
);

public record OpenF1RaceControl(
    int SessionKey,
    DateTime Date,
    int? LapNumber,
    string Category,
    string? Flag,
    string? Scope,
    int? DriverNumber,
    string Message
);

public interface IOpenF1Client
{
    Task<IReadOnlyList<OpenF1Meeting>> GetMeetingsAsync(int year, CancellationToken ct = default);
    Task<IReadOnlyList<OpenF1Session>> GetSessionsByYearAsync(int year, CancellationToken ct = default);
    Task<IReadOnlyList<OpenF1Driver>> GetDriversAsync(int sessionKey, CancellationToken ct = default);
    Task<IReadOnlyList<OpenF1Lap>> GetLapsAsync(int sessionKey, CancellationToken ct = default);
    Task<IReadOnlyList<OpenF1Stint>> GetStintsAsync(int sessionKey, CancellationToken ct = default);
    Task<IReadOnlyList<OpenF1PitStop>> GetPitStopsAsync(int sessionKey, CancellationToken ct = default);
    Task<IReadOnlyList<OpenF1RaceControl>> GetRaceControlEventsAsync(int sessionKey, CancellationToken ct = default);
}
