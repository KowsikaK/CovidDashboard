using Microsoft.AspNetCore.SignalR;
using CovidDashboard.Api.Services;

namespace CovidDashboard.Api.Hubs;

public class OutbreakHub : Hub
{
    private readonly IOutbreakDataStore _store;
    private readonly ILogger<OutbreakHub> _logger;

    public OutbreakHub(IOutbreakDataStore store, ILogger<OutbreakHub> logger)
    {
        _store  = store;
        _logger = logger;
    }

    /// <summary>
    /// Client calls this right after connecting to receive a full region snapshot.
    /// Responds only to the calling client via the "InitialData" method.
    /// </summary>
    public async Task RequestInitialData()
    {
        var regions = _store.GetAllRegions();
        _logger.LogInformation("Client {ConnectionId} requested initial data — sending {Count} regions",
            Context.ConnectionId, regions.Count);

        await Clients.Caller.SendAsync("InitialData", regions);
    }

    public override Task OnConnectedAsync()
    {
        _logger.LogInformation("Client connected: {ConnectionId}", Context.ConnectionId);
        return base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("Client disconnected: {ConnectionId}", Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }
}
