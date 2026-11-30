using AirHockey.Server.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace AirHockey.Server.Services;

public class GameLoopService : BackgroundService
{
    private readonly RoomManager _roomManager;
    private readonly IHubContext<GameHub> _hubContext;
    private readonly ILogger<GameLoopService> _logger;

    public GameLoopService(
        RoomManager roomManager,
        IHubContext<GameHub> hubContext,
        ILogger<GameLoopService> logger)
    {
        _roomManager = roomManager;
        _hubContext = hubContext;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("GameLoopService started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Пока просто проходим по всем комнатам
                // Позже здесь будет физика
                var rooms = _roomManager.GetStartedRooms();

                foreach (var room in rooms)
                {
                    if (room.GameState is null || !room.GameState.IsRunning)
                        continue;

                    // Обновляем timestamp
                    room.GameState.Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

                    // Рассылаем состояние всем в комнате
                    await _hubContext.Clients.Group(room.Id)
                        .SendAsync("GameStateUpdate", room.GameState, stoppingToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in game loop");
            }

            // Тик \~30 раз в секунду
            await Task.Delay(33, stoppingToken);
        }
    }
}