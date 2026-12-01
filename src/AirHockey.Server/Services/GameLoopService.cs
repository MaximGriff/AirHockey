using AirHockey.Server.Hubs;
using Microsoft.AspNetCore.SignalR;
using static AirHockey.Server.Services.RoomManager;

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

        const float TableHalfWidth = 8f;      // от -8 до +8 по X
        const float TableHalfHeight = 4.5f;   // от -4.5 до +4.5 по Y

        const float PaddleSpeed = 14f;
        const float DeltaTime = 0.033f;

        // Границы для бит (каждая бита только на своей половине)
        const float LeftPaddleMaxX = -1.2f;
        const float RightPaddleMinX = 1.2f;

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

                    var state = room.GameState;

                    // === 1. Применяем ввод живых игроков ===
                    foreach (var player in room.Players.Where(p => !p.IsBot))
                    {
                        if (!room.LastInputs.TryGetValue(player.ConnectionId, out var input))
                            continue;

                        var paddle = player.Side == 0 ? state.LeftPaddle : state.RightPaddle;

                        // Ограничиваем целевую позицию границами стола и своей половиной
                        float targetX = input.TargetX;
                        float targetY = Math.Clamp(input.TargetY, -TableHalfHeight, TableHalfHeight);

                        if (player.Side == 0) // левая бита
                        {
                            targetX = Math.Clamp(targetX, -TableHalfWidth, LeftPaddleMaxX);
                        }
                        else // правая бита
                        {
                            targetX = Math.Clamp(targetX, RightPaddleMinX, TableHalfWidth);
                        }

                        // Плавное движение к целевой точке
                        float dx = targetX - paddle.Position.X;
                        float dy = targetY - paddle.Position.Y;

                        float moveX = Math.Clamp(dx, -PaddleSpeed * DeltaTime, PaddleSpeed * DeltaTime);
                        float moveY = Math.Clamp(dy, -PaddleSpeed * DeltaTime, PaddleSpeed * DeltaTime);

                        paddle.Position.X += moveX;
                        paddle.Position.Y += moveY;
                    }

                    // === 2. Простой бот ===
                    var bot = room.Players.FirstOrDefault(p => p.IsBot);
                    if (bot is not null)
                    {
                        var botPaddle = bot.Side == 0 ? state.LeftPaddle : state.RightPaddle;

                        // Бот пытается быть на одной линии с шайбой, но остаётся на своей половине
                        float targetX = state.Puck.Position.X;
                        float targetY = state.Puck.Position.Y;

                        targetY = Math.Clamp(targetY, -TableHalfHeight, TableHalfHeight);

                        if (bot.Side == 0)
                            targetX = Math.Clamp(targetX, -TableHalfWidth, LeftPaddleMaxX);
                        else
                            targetX = Math.Clamp(targetX, RightPaddleMinX, TableHalfWidth);

                        float dx = targetX - botPaddle.Position.X;
                        float dy = targetY - botPaddle.Position.Y;

                        // Бот чуть медленнее игрока
                        float botSpeed = PaddleSpeed * 0.65f;
                        float moveX = Math.Clamp(dx, -botSpeed * DeltaTime, botSpeed * DeltaTime);
                        float moveY = Math.Clamp(dy, -botSpeed * DeltaTime, botSpeed * DeltaTime);

                        botPaddle.Position.X += moveX;
                        botPaddle.Position.Y += moveY;
                    }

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