using AirHockey.Server.Data.Entities;
using AirHockey.Server.Services;
using AirHockey.Shared.Enums;
using AirHockey.Shared.Models;
using Microsoft.AspNetCore.SignalR;

namespace AirHockey.Server.Hubs;

public class GameHub : Hub
{
    private readonly RoomManager _roomManager;
    private readonly MatchService _matchService;
    public GameHub(RoomManager roomManager, MatchService matchService)
    {
        _roomManager = roomManager;
        _matchService = matchService;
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

        if (room is null)
            return null;

        await Groups.AddToGroupAsync(Context.ConnectionId, room.Id);

        // Сообщаем всем в комнате, что состав изменился
        await Clients.Group(room.Id).SendAsync("RoomUpdated", room);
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
        await Groups.AddToGroupAsync(Context.ConnectionId, room.Id);

        //Сообщаем всем в комнате, что игра началась 
        await Clients.Group(roomId).SendAsync("GameStarted", room.GameState);
        return true;
    }

    public Task SendInput(PlayerInput input)
    {
        var room = _roomManager.GetRoomByConnection(Context.ConnectionId);
        if (room is null || !room.IsStarted || room.GameState is null)
            return Task.CompletedTask;

        // Сохраняем ввод
        room.SetInput(Context.ConnectionId, input);

        return Task.CompletedTask;
    }

    public async Task LeaveRoom()
    {
        var room = _roomManager.LeaveRoom(Context.ConnectionId);

        if (room != null)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, room.Id);

            // Сообщаем остальным в комнате
            await Clients.Group(room.Id).SendAsync("RoomUpdated", room.ToRoomInfo());

            // Если комната пустая — можно удалить
            if (room.Players.Count == 0)
            {
                _roomManager.RemoveRoom(room.Id);
            }
        }
    }

    // Получить последние матчи
    public async Task<List<MatchEntity>> GetMatchHistory(int count = 20)
    {
        return await _matchService.GetRecentMatchesAsync(count);
    }

    // Получить статистику игрока
    public async Task<PlayerStatsEntity?> GetPlayerStats(string nickname)
    {
        return await _matchService.GetPlayerStatsAsync(nickname);
    }

    // Получить топ игроков
    public async Task<List<PlayerStatsEntity>> GetLeaderboard(int count = 10)
    {
        return await _matchService.GetLeaderboardAsync(count);
    }

    public async Task PauseGame()
    {
        var room = _roomManager.GetRoomByConnectionId(Context.ConnectionId);
        if (room?.GameState != null)
        {
            room.GameState.IsRunning = false;
            await Clients.Group(room.Id).SendAsync("GamePaused");
        }
    }

    public async Task ResumeGame()
    {
        var room = _roomManager.GetRoomByConnectionId(Context.ConnectionId);
        if (room?.GameState != null)
        {
            room.GameState.IsRunning = true;
            await Clients.Group(room.Id).SendAsync("GameResumed");
        }
    }

}