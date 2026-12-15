using F1Telemetry.API.Hubs;
using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using Moq;

namespace F1Telemetry.Tests.Hubs;

public class F1TelemetryHubTests
{
    [Fact(DisplayName = "JoinSession deve adicionar conexão ao grupo da sessão")]
    public async Task JoinSession_AddsConnectionToSessionGroup()
    {
        // Arrange
        var groupsMock = new Mock<IGroupManager>();
        var contextMock = new Mock<HubCallerContext>();
        contextMock.SetupGet(c => c.ConnectionId).Returns("conn-123");

        var hub = new F1TelemetryHub
        {
            Groups = groupsMock.Object,
            Context = contextMock.Object
        };

        // Act
        await hub.JoinSession(9158);

        // Assert
        F1TelemetryHub.GetSessionGroup(9158).Should().Be("session_9158");
        groupsMock.Verify(
            g => g.AddToGroupAsync("conn-123", "session_9158", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact(DisplayName = "LeaveSession deve remover conexão do grupo da sessão")]
    public async Task LeaveSession_RemovesConnectionFromSessionGroup()
    {
        // Arrange
        var groupsMock = new Mock<IGroupManager>();
        var contextMock = new Mock<HubCallerContext>();
        contextMock.SetupGet(c => c.ConnectionId).Returns("conn-123");

        var hub = new F1TelemetryHub
        {
            Groups = groupsMock.Object,
            Context = contextMock.Object
        };

        // Act
        await hub.LeaveSession(9158);

        // Assert
        groupsMock.Verify(
            g => g.RemoveFromGroupAsync("conn-123", "session_9158", It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
