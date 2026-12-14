using F1Telemetry.Domain.Entities;

namespace F1Telemetry.Application.DTOs;

public record GrandPrixDto(
    int MeetingKey,
    int SeasonYear,
    int RoundNumber,
    string CountryName,
    string CircuitShortName
);

public record SeasonDto(
    int Year,
    IReadOnlyList<GrandPrixDto> GrandPrixes
);

public record SessionDto(
    int SessionKey,
    int MeetingKey,
    string SessionName,
    DateTime DateStart
);

public static class HistoricalMappings
{
    public static GrandPrixDto ToDto(this GrandPrix gp) => new(
        gp.MeetingKey,
        gp.SeasonYear,
        gp.RoundNumber,
        gp.CountryName,
        gp.CircuitShortName
    );

    public static SeasonDto ToDto(this Season season) => new(
        season.Year,
        season.GrandPrixes
            .OrderBy(g => g.RoundNumber)
            .Select(g => g.ToDto())
            .ToList()
    );

    public static SessionDto ToDto(this Session session) => new(
        session.SessionKey,
        session.MeetingKey,
        session.SessionName,
        session.DateStart
    );
}
