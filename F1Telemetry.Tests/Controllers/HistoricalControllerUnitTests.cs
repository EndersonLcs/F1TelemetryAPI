using F1Telemetry.API.Controllers;
using F1Telemetry.Application.DTOs;
using F1Telemetry.Domain.Entities;
using F1Telemetry.Domain.Interfaces;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Moq;

namespace F1Telemetry.Tests.Controllers;

public class HistoricalControllerUnitTests
{
    private readonly Mock<IHistoricalRepository> _repositoryMock;
    private readonly Mock<IHostEnvironment> _environmentMock;
    private readonly HistoricalController _controller;

    public HistoricalControllerUnitTests()
    {
        _repositoryMock = new Mock<IHistoricalRepository>();
        _environmentMock = new Mock<IHostEnvironment>();
        _environmentMock.Setup(e => e.EnvironmentName).Returns(Environments.Development);

        _controller = new HistoricalController(_repositoryMock.Object, _environmentMock.Object);
    }

    [Fact(DisplayName = "GetSeasons deve retornar lista de SeasonDto com seus GPs")]
    public async Task GetSeasons_ReturnsMappedSeasonDtos()
    {
        // Arrange
        var seasons = new[]
        {
            new Season
            {
                Year = 2024,
                GrandPrixes = new List<GrandPrix>
                {
                    new() { MeetingKey = 1234, SeasonYear = 2024, RoundNumber = 21, CountryName = "Brazil", CircuitShortName = "Interlagos" }
                }
            }
        };

        _repositoryMock.Setup(r => r.GetSeasonsWithGrandPrixesAsync())
            .ReturnsAsync(seasons);

        // Act
        var result = await _controller.GetSeasons();

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var dtos = okResult.Value.Should().BeAssignableTo<IEnumerable<SeasonDto>>().Subject.ToList();
        dtos.Should().HaveCount(1);
        dtos[0].Year.Should().Be(2024);
        dtos[0].GrandPrixes.Should().ContainSingle(g => g.CircuitShortName == "Interlagos");
    }

    [Fact(DisplayName = "GetSessionsByGrandPrix deve retornar 404 quando não houver sessões")]
    public async Task GetSessionsByGrandPrix_WhenEmpty_ReturnsNotFound()
    {
        // Arrange
        _repositoryMock.Setup(r => r.GetSessionsByGrandPrixAsync(9999))
            .ReturnsAsync(Array.Empty<Session>());

        // Act
        var result = await _controller.GetSessionsByGrandPrix(9999);

        // Assert
        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact(DisplayName = "SeedTestData deve retornar 404 fora do ambiente de Development")]
    public async Task SeedTestData_OutsideDevelopment_ReturnsNotFound()
    {
        // Arrange
        _environmentMock.Setup(e => e.EnvironmentName).Returns(Environments.Production);

        // Act
        var result = await _controller.SeedTestData();

        // Assert
        result.Should().BeOfType<NotFoundResult>();
        _repositoryMock.Verify(r => r.SeedInitialDataAsync(), Times.Never);
    }

    [Fact(DisplayName = "SeedTestData deve retornar 400 quando banco já estiver populado")]
    public async Task SeedTestData_WhenAlreadySeeded_ReturnsBadRequest()
    {
        // Arrange
        _repositoryMock.Setup(r => r.SeedInitialDataAsync()).ReturnsAsync(false);

        // Act
        var result = await _controller.SeedTestData();

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
    }
}
