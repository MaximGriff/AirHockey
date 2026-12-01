using AirHockey.Shared.Enums;
using AirHockey.Shared.Models;
using Microsoft.AspNetCore.SignalR.Client;

namespace AirHockey.Client.Mobile.Services;

public class SignalRService
{
    private HubConnection _hubConnection;
    public event Action? OnRoomsUpdated;

    public SignalRService()
    {
        // Для эмулятора Android используйте 10.0.2.2 вместо localhost
        string url = DeviceInfo.Platform == DevicePlatform.Android
            ? "http://10.0.2"
            : "http://localhost:5050/gamehub";

        _hubConnection = new HubConnectionBuilder()
            .WithUrl(url)
            .WithAutomaticReconnect()
            .Build();

        _hubConnection.On("RoomsUpdated", () => OnRoomsUpdated?.Invoke());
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
}
