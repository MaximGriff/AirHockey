using AirHockey.Shared.Enums;
using AirHockey.Shared.Game;
using AirHockey.Shared.Models;
using Microsoft.AspNetCore.SignalR.Client;

namespace AirHockey.Client.Mobile.Services;

public class SignalRService
{
    private readonly HubConnection _hubConnection;

    public event Action<RoomInfo>? OnRoomUpdated;
    public event Action<string>? OnRoomClosed;
    public event Action<GameState>? OnGameStarted;
    public event Action<GameState>? OnGameStateUpdated;

    public SignalRService()
    {
        string url = DeviceInfo.Platform == DevicePlatform.Android
            ? "http://10.0.2"
            : "http://localhost:5050/gamehub";

        _hubConnection = new HubConnectionBuilder()
            .WithUrl(url)
            .WithAutomaticReconnect()
            .Build();

        _hubConnection.On<RoomInfo>("RoomUpdated", room => OnRoomUpdated?.Invoke(room));
        _hubConnection.On<string>("RoomClosed", roomId => OnRoomClosed?.Invoke(roomId));
        _hubConnection.On<GameState>("GameStarted", state => OnGameStarted?.Invoke(state));
        _hubConnection.On<GameState>("GameStateUpdate", state => OnGameStateUpdated?.Invoke(state));
    }

    public async Task ConnectAsync()
    {
        if (_hubConnection.State == HubConnectionState.Disconnected)
            await _hubConnection.StartAsync();
    }

    public async Task<List<RoomInfo>> GetRoomsAsync() =>
        await _hubConnection.InvokeAsync<List<RoomInfo>>("GetRooms");

    public async Task<RoomInfo?> CreateRoomAsync(string name, GameMode mode, string nickname) =>
        await _hubConnection.InvokeAsync<RoomInfo?>("CreateRoom", name, mode, nickname);

    public async Task<RoomInfo?> JoinRoomAsync(string roomId, string nickname) =>
        await _hubConnection.InvokeAsync<RoomInfo?>("JoinRoom", roomId, nickname);

    public async Task<bool> StartGameAsync(string roomId) =>
        await _hubConnection.InvokeAsync<bool>("StartGame", roomId);

    public async Task SendPaddlePositionAsync(string roomId, Vector2Dto pos, Vector2Dto vel)
    {
        if (_hubConnection.State == HubConnectionState.Connected)
            await _hubConnection.SendAsync("UpdatePaddle", roomId, pos, vel);
    }
}
