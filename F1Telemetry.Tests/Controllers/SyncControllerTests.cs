using F1Telemetry.API.Controllers;
using F1Telemetry.Application.DTOs;
using F1Telemetry.Application.Interfaces;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Moq;

namespace F1Telemetry.Tests.Controllers;

public class SyncControllerTests
{
    private readonly Mock<IOpenF1SyncService> _syncServiceMock;
    private readonly Mock<IDistributedCache> _cacheMock;
    private readonly SyncController _controller;

    public SyncControllerTests()
    {
        _syncServiceMock = new Mock<IOpenF1SyncService>();
        _cacheMock = new Mock<IDistributedCache>();
        _controller = new SyncController(
            _syncServiceMock.Object,
            _cacheMock.Object,
            Mock.Of<ILogger<SyncController>>());
    }

    [Fact(DisplayName = "SyncSeason deve retornar 400 para anos anteriores a 2023")]
    public async Task SyncSeason_Before2023_ReturnsBadRequest()
    {
        var result = await _controller.SyncSeason(2020, CancellationToken.None);

        result.Should().BeOfType<BadRequestObjectResult>();
        _syncServiceMock.Verify(s => s.SyncSeasonAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "SyncSeason deve retornar 502 BadGateway quando OpenF1 estiver inacessível")]
    public async Task SyncSeason_WhenOpenF1Fails_ReturnsBadGateway()
    {
        _syncServiceMock.Setup(s => s.SyncSeasonAsync(2024, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Timeout"));

        var result = await _controller.SyncSeason(2024, CancellationToken.None);

        var statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(StatusCodes.Status502BadGateway);
    }

    [Fact(DisplayName = "SyncSessionTelemetry deve retornar 404 quando sessão não existir no banco")]
    public async Task SyncSessionTelemetry_WhenSessionNotFound_ReturnsNotFound()
    {
        _syncServiceMock.Setup(s => s.SyncSessionTelemetryAsync(9999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((SessionSyncResultDto?)null);

        var result = await _controller.SyncSessionTelemetry(9999, CancellationToken.None);

        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "SyncSessionTelemetry deve invalidar cache Redis e retornar 200 OK")]
    public async Task SyncSessionTelemetry_OnSuccess_InvalidatesCacheAndReturnsOk()
    {
        var dto = new SessionSyncResultDto(9636, 20, 1100, 35, 42);
        _syncServiceMock.Setup(s => s.SyncSessionTelemetryAsync(9636, It.IsAny<CancellationToken>()))
            .ReturnsAsync(dto);

        var result = await _controller.SyncSessionTelemetry(9636, CancellationToken.None);

        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.Value.Should().BeEquivalentTo(dto);
        _cacheMock.Verify(c => c.RemoveAsync("laptimes_session_9636", It.IsAny<CancellationToken>()), Times.Once);
    }
}
