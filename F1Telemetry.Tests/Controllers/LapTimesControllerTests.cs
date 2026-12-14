using System.Text;
using System.Text.Json;
using F1Telemetry.API.Controllers;
using F1Telemetry.Application.DTOs;
using F1Telemetry.Domain.Entities;
using F1Telemetry.Domain.Interfaces;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Moq;

namespace F1Telemetry.Tests.Controllers;

public class LapTimesControllerTests
{
    private readonly Mock<ILapTimeRepository> _repositoryMock;
    private readonly Mock<IDistributedCache> _cacheMock;
    private readonly Mock<ILogger<LapTimesController>> _loggerMock;
    private readonly LapTimesController _controller;

    public LapTimesControllerTests()
    {
        _repositoryMock = new Mock<ILapTimeRepository>();
        _cacheMock = new Mock<IDistributedCache>();
        _loggerMock = new Mock<ILogger<LapTimesController>>();

        _controller = new LapTimesController(_repositoryMock.Object, _cacheMock.Object, _loggerMock.Object);
    }

    [Fact(DisplayName = "GetLapTimes deve serializar e armazenar DTOs no cache mesmo com navegação cíclica Driver <-> LapTimes")]
    public async Task GetLapTimes_OnCacheMissWithCyclicNavigation_ReturnsOkAndCachesDto()
    {
        // Arrange
        int sessionKey = 9158;
        var driver = new Driver { DriverNumber = 44, FullName = "Lewis Hamilton", TeamName = "Mercedes" };
        var lap = new LapTime
        {
            Id = Guid.NewGuid(),
            SessionKey = sessionKey,
            DriverNumber = 44,
            LapNumber = 1,
            LapDurationMs = 82100,
            TireCompound = "SOFT",
            TireAge = 1,
            Driver = driver
        };
        // Simula o relationship fix-up do EF Core (ciclo de referência)
        driver.LapTimes.Add(lap);

        _cacheMock.Setup(c => c.GetAsync($"laptimes_session_{sessionKey}", It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[]?)null);

        _repositoryMock.Setup(r => r.GetLapTimesBySessionAsync(sessionKey))
            .ReturnsAsync(new[] { lap });

        // Act
        var result = await _controller.GetLapTimes(sessionKey);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var returnedLaps = okResult.Value.Should().BeAssignableTo<IEnumerable<LapTimeDto>>().Subject.ToList();
        returnedLaps.Should().HaveCount(1);
        returnedLaps[0].DriverNumber.Should().Be(44);
        returnedLaps[0].Driver!.FullName.Should().Be("Lewis Hamilton");

        _cacheMock.Verify(
            c => c.SetAsync(
                $"laptimes_session_{sessionKey}",
                It.IsAny<byte[]>(),
                It.IsAny<DistributedCacheEntryOptions>(),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact(DisplayName = "GetLapTimes deve retornar dados do cache em Cache HIT sem consultar o repositório")]
    public async Task GetLapTimes_OnCacheHit_ReturnsCachedDtosWithoutCallingRepository()
    {
        // Arrange
        int sessionKey = 9158;
        var cachedDtos = new[]
        {
            new LapTimeDto(Guid.NewGuid(), sessionKey, 44, 1, 81900, "SOFT", 1, new DriverDto(44, "Lewis Hamilton", "Mercedes"))
        };
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(cachedDtos));

        _cacheMock.Setup(c => c.GetAsync($"laptimes_session_{sessionKey}", It.IsAny<CancellationToken>()))
            .ReturnsAsync(bytes);

        // Act
        var result = await _controller.GetLapTimes(sessionKey);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var returnedLaps = okResult.Value.Should().BeAssignableTo<IEnumerable<LapTimeDto>>().Subject.ToList();
        returnedLaps.Should().BeEquivalentTo(cachedDtos);

        _repositoryMock.Verify(r => r.GetLapTimesBySessionAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact(DisplayName = "GetLapTimes deve usar fallback para o banco se o Redis falhar")]
    public async Task GetLapTimes_WhenCacheThrows_FallsBackToRepository()
    {
        // Arrange
        int sessionKey = 9158;
        var lap = new LapTime
        {
            Id = Guid.NewGuid(),
            SessionKey = sessionKey,
            DriverNumber = 44,
            LapNumber = 1,
            LapDurationMs = 82500
        };

        _cacheMock.Setup(c => c.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Redis offline"));
        _cacheMock.Setup(c => c.SetAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Redis offline"));

        _repositoryMock.Setup(r => r.GetLapTimesBySessionAsync(sessionKey))
            .ReturnsAsync(new[] { lap });

        // Act
        var result = await _controller.GetLapTimes(sessionKey);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var returnedLaps = okResult.Value.Should().BeAssignableTo<IEnumerable<LapTimeDto>>().Subject.ToList();
        returnedLaps.Should().HaveCount(1);
        returnedLaps[0].LapDurationMs.Should().Be(82500);
    }

    [Fact(DisplayName = "GetFastestLap deve retornar 404 NotFound quando sessão não tiver voltas")]
    public async Task GetFastestLap_WhenNoLapsExist_ReturnsNotFound()
    {
        // Arrange
        int sessionKey = 9999;

        _repositoryMock.Setup(r => r.GetFastestLapBySessionAsync(sessionKey))
            .ReturnsAsync((LapTime?)null);

        // Act
        var result = await _controller.GetFastestLap(sessionKey);

        // Assert
        result.Should().BeOfType<NotFoundObjectResult>();
        var notFoundResult = (NotFoundObjectResult)result;
        notFoundResult.Value.Should().BeEquivalentTo(new { message = "Nenhuma volta encontrada para esta sessão." });
    }

    [Fact(DisplayName = "GetFastestLap deve retornar 200 OK com a volta quando encontrar dados")]
    public async Task GetFastestLap_WhenLapsExist_ReturnsOkWithLap()
    {
        // Arrange
        int sessionKey = 9158;
        var fastestLap = new LapTime
        {
            Id = Guid.NewGuid(),
            SessionKey = sessionKey,
            DriverNumber = 44,
            LapDurationMs = 82000
        };

        _repositoryMock.Setup(r => r.GetFastestLapBySessionAsync(sessionKey))
            .ReturnsAsync(fastestLap);

        // Act
        var result = await _controller.GetFastestLap(sessionKey);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = (OkObjectResult)result;
        okResult.Value.Should().BeEquivalentTo(fastestLap.ToDto());
    }
}
