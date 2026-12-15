using Microsoft.AspNetCore.SignalR;

namespace F1Telemetry.API.Hubs;

public class F1TelemetryHub : Hub
{
    public static string GetSessionGroup(int sessionKey) => $"session_{sessionKey}";

    public Task JoinSession(int sessionKey)
    {
        return Groups.AddToGroupAsync(Context.ConnectionId, GetSessionGroup(sessionKey));
    }

    public Task LeaveSession(int sessionKey)
    {
        return Groups.RemoveFromGroupAsync(Context.ConnectionId, GetSessionGroup(sessionKey));
    }
}
