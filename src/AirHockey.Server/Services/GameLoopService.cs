using AirHockey.Server.Hubs;
using AirHockey.Shared.Enums;
using AirHockey.Shared.Game;
using Microsoft.AspNetCore.SignalR;

namespace AirHockey.Server.Services;

public class GameLoopService : BackgroundService
{
    private readonly RoomManager _roomManager;
    private readonly IHubContext<GameHub> _hubContext;
    private readonly ILogger<GameLoopService> _logger;

    // Размеры стола (совпадают с клиентом)
    private const float HalfLength = 8.0f; // X: от -8 до +8
    private const float HalfWidth = 5.0f;  // Y: от -5 до +5
    private const float GoalHalfWidth = 1.8f; // Ширина ворот 3.6
    private const float PaddleRadius = 0.8f;
    private const float PuckRadius = 0.5f;
    private const int WinScore = 7;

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
        const float dt = 0.033f; // ~30 FPS

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var rooms = _roomManager.GetStartedRooms();

                foreach (var room in rooms)
                {
                    var state = room.GameState;
                    if (state is null || !state.IsRunning || state.IsFinished)
                        continue;

                    // Начальный толчок шайбы при старте раунда
                    if (state.Puck.Position.X == 0 && state.Puck.Position.Y == 0 &&
                        state.Puck.Velocity.X == 0 && state.Puck.Velocity.Y == 0)
                    {
                        state.Puck.Velocity.X = Random.Shared.Next(2) == 0 ? 4f : -4f;
                        state.Puck.Velocity.Y = (float)(Random.Shared.NextDouble() * 4 - 2);
                    }

                    // 1. Логика Бота (если режим PlayerVsBot, бот играет за Side 1 справа)
                    if (room.Mode == GameMode.PlayerVsBot)
                    {
                        UpdateBot(state, dt);
                    }

                    // 2. Движение шайбы и трение
                    state.Puck.Position.X += state.Puck.Velocity.X * dt;
                    state.Puck.Position.Y += state.Puck.Velocity.Y * dt;
                    state.Puck.Velocity.X *= 0.992f;
                    state.Puck.Velocity.Y *= 0.992f;

                    // 3. Проверка голов (левые ворота X <= -8, правые ворота X >= +8)
                    if (MathF.Abs(state.Puck.Position.Y) < GoalHalfWidth)
                    {
                        if (state.Puck.Position.X - PuckRadius <= -HalfLength)
                        {
                            state.ScoreRight++;
                            CheckWinOrReset(state, towardsLeft: true);
                        }
                        else if (state.Puck.Position.X + PuckRadius >= HalfLength)
                        {
                            state.ScoreLeft++;
                            CheckWinOrReset(state, towardsLeft: false);
                        }
                    }

                    // 4. Отскок шайбы от бортов
                    if (state.Puck.Position.Y - PuckRadius < -HalfWidth)
                    {
                        state.Puck.Position.Y = -HalfWidth + PuckRadius;
                        state.Puck.Velocity.Y = MathF.Abs(state.Puck.Velocity.Y) * 0.9f;
                    }
                    else if (state.Puck.Position.Y + PuckRadius > HalfWidth)
                    {
                        state.Puck.Position.Y = HalfWidth - PuckRadius;
                        state.Puck.Velocity.Y = -MathF.Abs(state.Puck.Velocity.Y) * 0.9f;
                    }

                    if (state.Puck.Position.X - PuckRadius < -HalfLength)
                    {
                        state.Puck.Position.X = -HalfLength + PuckRadius;
                        state.Puck.Velocity.X = MathF.Abs(state.Puck.Velocity.X) * 0.9f;
                    }
                    else if (state.Puck.Position.X + PuckRadius > HalfLength)
                    {
                        state.Puck.Position.X = HalfLength - PuckRadius;
                        state.Puck.Velocity.X = -MathF.Abs(state.Puck.Velocity.X) * 0.9f;
                    }

                    // 5. Столкновение шайбы с битами
                    ResolveCollision(state.Puck, state.LeftPaddle);
                    ResolveCollision(state.Puck, state.RightPaddle);

                    // Ограничение максимальной скорости шайбы
                    float speed = MathF.Sqrt(state.Puck.Velocity.X * state.Puck.Velocity.X + state.Puck.Velocity.Y * state.Puck.Velocity.Y);
                    if (speed > 22f)
                    {
                        state.Puck.Velocity.X = (state.Puck.Velocity.X / speed) * 22f;
                        state.Puck.Velocity.Y = (state.Puck.Velocity.Y / speed) * 22f;
                    }

                    state.Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

                    await _hubContext.Clients.Group(room.Id)
                        .SendAsync("GameStateUpdate", state, stoppingToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in game loop");
            }

            await Task.Delay(33, stoppingToken);
        }
    }

    private void UpdateBot(GameState state, float dt)
    {
        var bot = state.RightPaddle;
        float botSpeed = 9f;

        float targetY = Math.Clamp(state.Puck.Position.Y, -HalfWidth + PaddleRadius, HalfWidth - PaddleRadius);
        float targetX = state.Puck.Position.X > 0
            ? Math.Clamp(state.Puck.Position.X + 0.5f, PaddleRadius, HalfLength - PaddleRadius)
            : 6.0f;

        float prevX = bot.Position.X;
        float prevY = bot.Position.Y;

        bot.Position.X += MathF.Sign(targetX - bot.Position.X) * MathF.Min(MathF.Abs(targetX - bot.Position.X), botSpeed * dt);
        bot.Position.Y += MathF.Sign(targetY - bot.Position.Y) * MathF.Min(MathF.Abs(targetY - bot.Position.Y), botSpeed * dt);

        bot.Velocity.X = (bot.Position.X - prevX) / dt;
        bot.Velocity.Y = (bot.Position.Y - prevY) / dt;
    }

    private void ResolveCollision(PuckState puck, PaddleState paddle)
    {
        float dx = puck.Position.X - paddle.Position.X;
        float dy = puck.Position.Y - paddle.Position.Y;
        float dist = MathF.Sqrt(dx * dx + dy * dy);
        float minDist = PuckRadius + PaddleRadius;

        if (dist < minDist && dist > 0.0001f)
        {
            float nx = dx / dist;
            float ny = dy / dist;

            // Выталкиваем шайбу, чтобы не залипала в бите
            puck.Position.X = paddle.Position.X + nx * minDist;
            puck.Position.Y = paddle.Position.Y + ny * minDist;

            // Отражаем скорость и добавляем импульс от удара битой
            float relVx = puck.Velocity.X - paddle.Velocity.X;
            float relVy = puck.Velocity.Y - paddle.Velocity.Y;
            float sepVel = relVx * nx + relVy * ny;

            if (sepVel < 0)
            {
                puck.Velocity.X -= 1.85f * sepVel * nx;
                puck.Velocity.Y -= 1.85f * sepVel * ny;
            }
        }
    }

    private void CheckWinOrReset(GameState state, bool towardsLeft)
    {
        if (state.ScoreLeft >= WinScore)
        {
            state.IsFinished = true;
            state.IsRunning = false;
            state.WinnerSide = 0;
            return;
        }
        if (state.ScoreRight >= WinScore)
        {
            state.IsFinished = true;
            state.IsRunning = false;
            state.WinnerSide = 1;
            return;
        }

        // Сброс шайбы в центр после гола
        state.Puck.Position = new Vector2Dto(0, 0);
        state.Puck.Velocity = new Vector2Dto(towardsLeft ? -4f : 4f, 0);
    }
}
