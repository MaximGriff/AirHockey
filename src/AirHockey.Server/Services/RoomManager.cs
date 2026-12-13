using AirHockey.Shared.Enums;
using AirHockey.Shared.Game;
using AirHockey.Shared.Models;
using System.Collections.Concurrent;

namespace AirHockey.Server.Services;

public class RoomManager
{
    private readonly ConcurrentDictionary<string, Room> _rooms = new();

    public RoomInfo? CreateRoom(string name, GameMode mode,
        string connectionId, string nickname)
    {
        var room = new Room
        {
            Id = Guid.NewGuid().ToString("N")[..8],
            Name = string.IsNullOrWhiteSpace(name) ? "Room" : name.Trim(),
            Mode = mode
        };

        // Добавляем создателя
        var player = new PlayerInfo
        {
            ConnectionId = connectionId,
            Nickname = string.IsNullOrWhiteSpace(nickname) ? "Player" : nickname.Trim(),
            IsBot = false,
            Side = 0
        };

        room.Players.Add(player);

        // Если режим против бота — сразу добавляем бота
        if (mode == GameMode.PlayerVsBot)
        {
            room.Players.Add(new PlayerInfo
            {
                ConnectionId = "bot",
                Nickname = "Bot",
                IsBot = true,
                Side = 1
            });
        }

        _rooms.TryAdd(room.Id, room);

        return room.ToRoomInfo();
    }

    public  IReadOnlyList<Room> GetStartedRooms()
    {
        return _rooms.Values.Where(r => r.IsStarted && r.GameState is not null).ToList();
    }

    //public IReadOnlyList<RoomInfo> GetAvailableRooms()
    //{
    //    return _rooms.Values
    //        .Where(r => !r.IsStarted && r.Players.Count < 2)
    //        .Select(r => r.ToRoomInfo())
    //        .ToList();
    //}

    public Room GetRoomByConnectionId(string connectionId)
    {
        return _rooms.Values.FirstOrDefault(r => r.Players.Any(p => p.ConnectionId == connectionId));
    }

    public RoomInfo? JoinRoom(string roomId, string connectionId, string nickname)
    {
        if (!_rooms.TryGetValue(roomId, out var room))
            return null;

        if (room.IsStarted || room.Players.Count >= 2)
            return null;

        // Не даём одному человеку зайти дважды
        if (room.Players.Any(p => p.ConnectionId == connectionId))
            return room.ToRoomInfo();

        var player = new PlayerInfo
        {
            ConnectionId = connectionId,
            Nickname = string.IsNullOrWhiteSpace(nickname) ? "Player" : nickname.Trim(),
            IsBot = false,
            Side = room.Players.Count // 0 или 1
        };

        room.Players.Add(player);
        return room.ToRoomInfo();
    }

    public Room LeaveRoom(string connectionId)
    {
        foreach (var room in _rooms.Values)
        {
            var player = room.Players.FirstOrDefault(p => p.ConnectionId == connectionId);
            if (player != null)
            {
                room.Players.Remove(player);
                room.LastInputs.Remove(connectionId);

                // Если игра шла — можно остановить
                if (room.IsStarted && room.GameState != null)
                {
                    room.GameState.IsRunning = false;
                    room.IsStarted = false;
                }

                return room;
            }
        }

        return null;
    }



    public IReadOnlyList<RoomInfo> GetAvailableRooms()
    {
        return _rooms.Values
            .Where(r => !r.IsStarted && r.Players.Count(p => !p.IsBot) < 2)
            .Select(r => r.ToRoomInfo())
            .ToList();
    }

    public Room? GetRoomByConnection(string connectionId)
    {
        return _rooms.Values.FirstOrDefault(r => r.Players.Any(p => p.ConnectionId == connectionId));
    }


    public Room? GetRoom(string roomId)
    {
        _rooms.TryGetValue(roomId, out var room);
        return room;
    }


    // Внутренний класс комнаты 
    public class Room
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public GameMode Mode { get; set; }
        public bool IsStarted { get; set; }

        // Последний ввод от каждого игрока (ключ — ConnectionId)
        public Dictionary<string, PlayerInput> LastInputs { get; set; } = new();
        public GameState? GameState { get; set; }
        public PuckState? Puck { get; set; }
        public List<PlayerInfo> Players { get; set; } = new();

        public RoomInfo ToRoomInfo() => new()
        {
            Id = Id,
            Name = Name,
            Mode = Mode,
            PlayersCount = Players.Count(p => !p.IsBot),
            MaxPlayers = 2,
            IsStarted = IsStarted,
            Players = Players.Select(p => new PlayerInfo
            {
                ConnectionId = p.ConnectionId,
                Nickname = p.Nickname,
                Side = p.Side,
                IsBot = p.IsBot
            }).ToList()
        };

        public void InitializeGameState()
        {
            GameState = new GameState
            {
                RoomId = Id,
                IsRunning = false,
                ScoreLeft = 0,
                ScoreRight = 0,

                LeftPaddle = new PaddleState
                {
                    Side = 0,
                    Position = new Vector2Dto(-6f, 0f),
                    Velocity = new Vector2Dto()
                },

                RightPaddle = new PaddleState
                {
                    Side = 1,
                    Position = new Vector2Dto(6f, 0f),
                    Velocity = new Vector2Dto()
                },
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Puck = new PuckState
                {
                    Position = new Vector2Dto(0f, 0f),
                    Velocity = new Vector2Dto(
                    (Random.Shared.NextSingle() > 0.5f ? 1f : -1f) * 4.5f,  // стартовая скорость по X
                    (Random.Shared.NextSingle() - 0.5f) * 3f                 // небольшая скорость по Y
                )
                }
            };

            
        }

        public void SetInput(string connectionId, PlayerInput input)
        {
            LastInputs[connectionId] = input;
        }

    }
    public void ResetRoom(string roomId)
    {
        if (_rooms.TryGetValue(roomId, out var room))
        {
            room.IsStarted = false;
            room.GameState = null;
            room.LastInputs.Clear();
        }
    }

    public void RemoveRoom(string roomId)
    {
        _rooms.TryRemove(roomId, out _);
    }

    public bool StartGame(string roomId, string connectionId)
    {
        if (!_rooms.TryGetValue(roomId, out var room))
        {
            return false;
        }

        //Проверяем, что игрок находится в этой комнате
        if (!room.Players.Any(p => p.ConnectionId == connectionId))
        {
            return false;
        }
        
        // В режиме PvP нужно 2 живых игрока
        if (room.Mode == GameMode.PlayerVsPlayer && room.Players.Count(p => !p.IsBot) < 2)
        {
            return false;
        }

        if (room.IsStarted)
        {
            return false;
        }

        room.IsStarted = true;
        room.InitializeGameState();
        room.GameState!.IsRunning = true;

        return true;
    }
}