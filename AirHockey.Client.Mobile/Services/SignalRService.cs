using AirHockey.Shared.Enums;
using AirHockey.Shared.Game;
using AirHockey.Shared.Models;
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

    public event Action<RoomInfo>? OnRoomUpdated;
    public event Action<string>? OnRoomClosed;
    public event Action<GameState>? OnGameStarted;
    public event Action<GameState>? OnGameStateUpdated;
    public event Action<GameState>? OnGameOver;

    protected virtual void RegisterHandlers()
    {
        _hubConnection?.On<RoomInfo>("RoomUpdated", room => OnRoomUpdated?.Invoke(room));
        _hubConnection?.On<string>("RoomClosed", roomId => OnRoomClosed?.Invoke(roomId));
        _hubConnection?.On<GameState>("GameStarted", state => OnGameStarted?.Invoke(state));
        _hubConnection?.On<GameState>("GameStateUpdate", state => OnGameStateUpdated?.Invoke(state));
        _hubConnection?.On<GameState>("GameOver", state => OnGameOver?.Invoke(state));
    }

    public async Task SendInputAsync(float targetX, float targetY)
    {
        if (_hubConnection is { State: HubConnectionState.Connected })
        {
            var input = new PlayerInput { TargetX = targetX, TargetY = targetY };
            await _hubConnection.SendAsync("SendInput", input);
        }
    }

    public async Task<List<RoomInfo>> GetRoomsAsync() =>
        _hubConnection is null ? new() : await _hubConnection.InvokeAsync<List<RoomInfo>>("GetRooms");

    public async Task<RoomInfo?> CreateRoomAsync(string name, GameMode mode, string nickname) =>
        _hubConnection is null ? null : await _hubConnection.InvokeAsync<RoomInfo?>("CreateRoom", name, mode, nickname);

    public async Task<RoomInfo?> JoinRoomAsync(string roomId, string nickname) =>
        _hubConnection is null ? null : await _hubConnection.InvokeAsync<RoomInfo?>("JoinRoom", roomId, nickname);

    public async Task<bool> StartGameAsync(string roomId) =>
        _hubConnection is not null && await _hubConnection.InvokeAsync<bool>("StartGame", roomId);
}
