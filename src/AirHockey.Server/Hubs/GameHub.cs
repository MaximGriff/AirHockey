using AirHockey.Server.Services;
using AirHockey.Shared.Enums;
using AirHockey.Shared.Game;
using AirHockey.Shared.Models;
using Microsoft.AspNetCore.SignalR;

namespace AirHockey.Server.Hubs;

public class GameHub : Hub
{
    private readonly RoomManager _roomManager;

    public GameHub(RoomManager roomManager)
    {
        _roomManager = roomManager;
    }

    public async Task<RoomInfo> CreateRoom(string roomName, GameMode mode, string nickname)
    {
        var room = _roomManager.CreateRoom(roomName, mode, Context.ConnectionId, nickname);

        if (room is null)
            return null;

        // Добавляем соединение в группу SignalR (по Id комнаты)
        await Groups.AddToGroupAsync(Context.ConnectionId, room.Id);

        await Clients.Caller.SendAsync("RoomUpdated", room);

        //await Clients.Caller.SendAsync("RoomCreated", room);
        return room;
    }

    public async Task<RoomInfo?> JoinRoom(string roomId, string nickname)
    {
        var room = _roomManager.JoinRoom(roomId, Context.ConnectionId, nickname);
        if (room is null) return null;

        await Groups.AddToGroupAsync(Context.ConnectionId, room.Id);
        await Clients.Group(room.Id).SendAsync("RoomUpdated", room);

        // Если зашел 2-й игрок — сразу запускаем игру для обоих
        if (room.PlayersCount == 2 && _roomManager.StartGame(room.Id, Context.ConnectionId))
        {
            var fullRoom = _roomManager.GetRoom(room.Id);
            if (fullRoom?.GameState != null)
            {
                await Clients.Group(room.Id).SendAsync("GameStarted", fullRoom.GameState);
            }
        }

        return room;
    }


    public Task<List<RoomInfo>> GetRooms()
    {
        return Task.FromResult(_roomManager.GetAvailableRooms().ToList());
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var room = _roomManager.GetRoomByConnection(Context.ConnectionId);

        if (room is not null)
        {
            _roomManager.LeaveRoom(Context.ConnectionId);

            // Если комната ещё существует — уведомляем оставшихся
            var updated = _roomManager.GetRoom(room.Id);

            if (updated is not null)
            {
                await Clients.Group(room.Id).SendAsync("RoomUpdated", updated.ToRoomInfo());
            }
            else
            {
                await Clients.Group(room.Id).SendAsync("RoomClosed", room.Id);
            }
        }

        await base.OnDisconnectedAsync(exception);
    }

    public async Task<bool> StartGame(string roomId)
    {
        var success = _roomManager.StartGame(roomId, Context.ConnectionId);

        if (!success)
        {
            return false;
        }

        var room = _roomManager.GetRoom(roomId);
        if (room?.GameState is null)
        {
            return false;
        }

        //Сообщаем всем в комнате, что игра началась 
        await Clients.Group(roomId).SendAsync("GameStarted", room.GameState);
        return true;
    }

    public Task UpdatePaddle(string roomId, Vector2Dto position, Vector2Dto velocity)
    {
        var room = _roomManager.GetRoom(roomId);
        if (room?.GameState is null) return Task.CompletedTask;

        var player = room.Players.FirstOrDefault(p => p.ConnectionId == Context.ConnectionId);
        if (player is null) return Task.CompletedTask;

        var paddle = player.Side == 0 ? room.GameState.LeftPaddle : room.GameState.RightPaddle;
        paddle.Position = position;
        paddle.Velocity = velocity;

        return Task.CompletedTask;
    }

}