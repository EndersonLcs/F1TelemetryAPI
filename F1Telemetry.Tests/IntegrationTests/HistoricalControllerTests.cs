using System.Net;
using System.Net.Http.Json;
using F1Telemetry.Application.DTOs;
using F1Telemetry.Infrastructure.Data;
using F1Telemetry.Tests.Setup;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace F1Telemetry.Tests.IntegrationTests;

// IClassFixture injeta o nosso Testcontainer (o banco no Docker)
public class HistoricalControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public HistoricalControllerTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();

        // Aplica as migrations reais no banco de dados efêmero antes de testar
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<F1TelemetryDbContext>();
        context.Database.Migrate();
    }

    [Fact]
    public async Task Should_Execute_Historical_Data_Journey_Successfully()
    {
        // 1. Arrange: Executar o Seed para popular o banco de QA
        var seedResponse = await _client.PostAsync("/api/v1/historical/seed", null);
        seedResponse.EnsureSuccessStatusCode();

        // 2. Act & Assert (RF03): Consulta do Arquivo de Temporadas
        var seasonsResponse = await _client.GetAsync("/api/v1/historical/seasons");
        seasonsResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var seasons = await seasonsResponse.Content.ReadFromJsonAsync<List<SeasonDto>>();
        seasons.Should().NotBeNull().And.HaveCount(1);
        seasons!.First().Year.Should().Be(2024);
        seasons.First().GrandPrixes.First().CountryName.Should().Be("Brazil");

        // 3. Act & Assert (RF02): Histórico do Fim de Semana (Sessões do GP)
        int gpMeetingKey = seasons.First().GrandPrixes.First().MeetingKey;
        var sessionsResponse = await _client.GetAsync($"/api/v1/historical/grandprix/{gpMeetingKey}/sessions");
        sessionsResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var sessions = await sessionsResponse.Content.ReadFromJsonAsync<List<SessionDto>>();
        sessions.Should().NotBeNull().And.HaveCount(1);
        sessions!.First().SessionKey.Should().Be(9158);
        sessions.First().SessionName.Should().Be("Practice 1");

        // 4. Act & Assert: Consulta de voltas e volta mais rápida da sessão populada
        int sessionKey = sessions.First().SessionKey;
        var lapsResponse = await _client.GetAsync($"/api/v1/sessions/{sessionKey}/laptimes");
        lapsResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var laps = await lapsResponse.Content.ReadFromJsonAsync<List<LapTimeDto>>();
        laps.Should().NotBeNull().And.HaveCountGreaterThanOrEqualTo(5);
        laps!.Should().OnlyContain(l => l.Driver != null && !string.IsNullOrWhiteSpace(l.Driver.FullName));

        var fastestResponse = await _client.GetAsync($"/api/v1/sessions/{sessionKey}/laptimes/fastest");
        fastestResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var fastestLap = await fastestResponse.Content.ReadFromJsonAsync<LapTimeDto>();
        fastestLap.Should().NotBeNull();
        fastestLap!.DriverNumber.Should().Be(1);
        fastestLap.LapDurationMs.Should().Be(71512);
        fastestLap.Driver!.NameAcronym.Should().Be("VER");

        // 5. Act & Assert: Pit Stops e Direção de Prova da sessão
        var pitStopsResponse = await _client.GetAsync($"/api/v1/sessions/{sessionKey}/pitstops");
        pitStopsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var pitStops = await pitStopsResponse.Content.ReadFromJsonAsync<List<PitStopDto>>();
        pitStops.Should().NotBeNull().And.HaveCount(2);

        var raceControlResponse = await _client.GetAsync($"/api/v1/sessions/{sessionKey}/racecontrol");
        raceControlResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var raceControlEvents = await raceControlResponse.Content.ReadFromJsonAsync<List<RaceControlEventDto>>();
        raceControlEvents.Should().NotBeNull().And.HaveCount(3);
    }
}
