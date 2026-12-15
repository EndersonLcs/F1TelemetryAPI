using F1Telemetry.Application.Interfaces;
using F1Telemetry.Infrastructure.Services;
using F1Telemetry.Tests.Fixtures;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace F1Telemetry.Tests.Services;

public class OpenF1SyncServiceTests : IClassFixture<DatabaseFixture>
{
    private readonly DatabaseFixture _fixture;

    public OpenF1SyncServiceTests(DatabaseFixture fixture)
    {
        _fixture = fixture;
    }

    private async Task ClearDatabaseAsync()
    {
        _fixture.DbContext.RaceControlEvents.RemoveRange(_fixture.DbContext.RaceControlEvents);
        _fixture.DbContext.PitStops.RemoveRange(_fixture.DbContext.PitStops);
        _fixture.DbContext.LapTimes.RemoveRange(_fixture.DbContext.LapTimes);
        _fixture.DbContext.Sessions.RemoveRange(_fixture.DbContext.Sessions);
        _fixture.DbContext.Drivers.RemoveRange(_fixture.DbContext.Drivers);
        _fixture.DbContext.GrandPrixes.RemoveRange(_fixture.DbContext.GrandPrixes);
        _fixture.DbContext.Seasons.RemoveRange(_fixture.DbContext.Seasons);
        await _fixture.DbContext.SaveChangesAsync();
        _fixture.DbContext.ChangeTracker.Clear();
    }

    [Fact(DisplayName = "SyncSeasonAsync deve persistir temporada, GPs com RoundNumber cronológico e sessões de forma idempotente")]
    public async Task SyncSeasonAsync_PersistsHierarchyIdempotently()
    {
        await ClearDatabaseAsync();

        var clientMock = new Mock<IOpenF1Client>();
        clientMock.Setup(c => c.GetMeetingsAsync(2024, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new OpenF1Meeting(1228, 2024, "Bahrain", "Sakhir", "Pre-Season Testing", new DateTime(2024, 2, 21, 7, 0, 0, DateTimeKind.Utc)),
                new OpenF1Meeting(1229, 2024, "Bahrain", "Sakhir", "Bahrain Grand Prix", new DateTime(2024, 2, 29, 11, 30, 0, DateTimeKind.Utc)),
                new OpenF1Meeting(1230, 2024, "Saudi Arabia", "Jeddah", "Saudi Arabian Grand Prix", new DateTime(2024, 3, 7, 13, 30, 0, DateTimeKind.Utc))
            });

        clientMock.Setup(c => c.GetSessionsByYearAsync(2024, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new OpenF1Session(9472, 1229, "Race", new DateTime(2024, 3, 2, 15, 0, 0, DateTimeKind.Utc)),
                new OpenF1Session(9480, 1230, "Race", new DateTime(2024, 3, 9, 17, 0, 0, DateTimeKind.Utc))
            });

        var service = new OpenF1SyncService(
            _fixture.DbContext,
            clientMock.Object,
            Mock.Of<ILogger<OpenF1SyncService>>());

        // Act: executa duas vezes para provar idempotência
        var firstResult = await service.SyncSeasonAsync(2024);
        var secondResult = await service.SyncSeasonAsync(2024);

        // Assert
        firstResult.GrandPrixesSynced.Should().Be(3);
        firstResult.SessionsSynced.Should().Be(2);
        secondResult.GrandPrixesSynced.Should().Be(3);

        var gps = await _fixture.DbContext.GrandPrixes
            .Where(g => g.SeasonYear == 2024)
            .OrderBy(g => g.RoundNumber)
            .ToListAsync();

        gps.Should().HaveCount(3);
        gps[0].RoundNumber.Should().Be(0); // Pre-Season Testing
        gps[1].RoundNumber.Should().Be(1); // Bahrain GP
        gps[2].RoundNumber.Should().Be(2); // Saudi Arabian GP
        gps[2].CircuitShortName.Should().Be("Jeddah");
    }

    [Fact(DisplayName = "SyncSessionTelemetryAsync deve cruzar laps com stints, salvar pit stops e direção de prova sem duplicar")]
    public async Task SyncSessionTelemetryAsync_EnrichesLapsWithStintsAndPersistsTelemetryIdempotently()
    {
        await ClearDatabaseAsync();

        var clientMock = new Mock<IOpenF1Client>();
        clientMock.Setup(c => c.GetMeetingsAsync(2024, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new OpenF1Meeting(1249, 2024, "Brazil", "Interlagos", "São Paulo Grand Prix", new DateTime(2024, 11, 1, 14, 30, 0, DateTimeKind.Utc))
            });
        clientMock.Setup(c => c.GetSessionsByYearAsync(2024, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new OpenF1Session(9636, 1249, "Race", new DateTime(2024, 11, 3, 15, 30, 0, DateTimeKind.Utc))
            });
        clientMock.Setup(c => c.GetDriversAsync(9636, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new OpenF1Driver(1, "Max Verstappen", "Red Bull Racing", "VER", "3671C6")
            });
        clientMock.Setup(c => c.GetLapsAsync(9636, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new OpenF1Lap(9636, 1, 1, null),        // volta incompleta deve ser ignorada
                new OpenF1Lap(9636, 1, 2, 81.456),      // stint 1 (INTERMEDIATE, age 0 + 1 = 1)
                new OpenF1Lap(9636, 1, 3, 80.123)       // stint 1 (INTERMEDIATE, age 0 + 2 = 2)
            });
        clientMock.Setup(c => c.GetStintsAsync(9636, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new OpenF1Stint(9636, 1, 1, 1, 20, "INTERMEDIATE", 0)
            });
        clientMock.Setup(c => c.GetPitStopsAsync(9636, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new OpenF1PitStop(9636, 1, 32, 23.45)
            });
        clientMock.Setup(c => c.GetRaceControlEventsAsync(9636, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new OpenF1RaceControl(9636, new DateTime(2024, 11, 3, 16, 15, 0, DateTimeKind.Utc), 30, "SafetyCar", null, "Track", null, "SAFETY CAR DEPLOYED")
            });

        var service = new OpenF1SyncService(
            _fixture.DbContext,
            clientMock.Object,
            Mock.Of<ILogger<OpenF1SyncService>>());

        await service.SyncSeasonAsync(2024);

        // Act: executa duas vezes para garantir re-sincronização idempotente
        await service.SyncSessionTelemetryAsync(9636);
        var result = await service.SyncSessionTelemetryAsync(9636);

        // Assert
        result.Should().NotBeNull();
        result!.DriversSynced.Should().Be(1);
        result.LapsSynced.Should().Be(2);
        result.PitStopsSynced.Should().Be(1);
        result.RaceControlEventsSynced.Should().Be(1);

        var savedLaps = await _fixture.DbContext.LapTimes
            .Include(l => l.Driver)
            .Where(l => l.SessionKey == 9636)
            .OrderBy(l => l.LapNumber)
            .ToListAsync();

        savedLaps.Should().HaveCount(2);
        savedLaps[0].LapDurationMs.Should().Be(81456);
        savedLaps[0].TireCompound.Should().Be("INTERMEDIATE");
        savedLaps[0].TireAge.Should().Be(1);
        savedLaps[0].Driver.NameAcronym.Should().Be("VER");
        savedLaps[0].Driver.TeamColor.Should().Be("3671C6");

        savedLaps[1].TireAge.Should().Be(2);

        var savedPits = await _fixture.DbContext.PitStops.Where(p => p.SessionKey == 9636).ToListAsync();
        savedPits.Should().ContainSingle(p => p.PitDurationMs == 23450 && p.LapNumber == 32);

        var savedEvents = await _fixture.DbContext.RaceControlEvents.Where(e => e.SessionKey == 9636).ToListAsync();
        savedEvents.Should().ContainSingle(e => e.Message == "SAFETY CAR DEPLOYED" && e.Category == "SafetyCar");
    }
}
