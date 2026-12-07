using Microsoft.AspNetCore.SignalR.Client;

namespace AirHockey.Client.Mobile.Services;

public class SignalRService
{
    protected HubConnection? _hubConnection;
    private readonly UdpServerDiscoveryService _discovery = new();
    public string ServerUrl { get; private set; } = string.Empty;

    public async Task ConnectAsync(string? manualIp = null)
    {
        if (_hubConnection is { State: HubConnectionState.Connected })
            return;

        if (!string.IsNullOrWhiteSpace(manualIp))
        {
            ServerUrl = $"http://{manualIp.Trim()}:5050/gamehub";
        }
        else
        {
            var discovered = await _discovery.DiscoverServerUrlAsync();
            ServerUrl = discovered ?? (DeviceInfo.Platform == DevicePlatform.Android
                ? "http://10.0.2"
                : "http://localhost:5050/gamehub");
        }

        _hubConnection = new HubConnectionBuilder()
            .WithUrl(ServerUrl)
            .WithAutomaticReconnect()
            .Build();

        RegisterHandlers();
        await _hubConnection.StartAsync();
    }

    protected virtual void RegisterHandlers() { }
}
