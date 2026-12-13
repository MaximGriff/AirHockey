using AirHockey.Server.Hubs;
using AirHockey.Shared.Game;
using Microsoft.AspNetCore.SignalR;
using System.Reflection.Metadata;
using static AirHockey.Server.Services.RoomManager;

namespace AirHockey.Server.Services;

public class GameLoopService : BackgroundService
{
    private readonly ILogger<GameLoopService> _logger;
    private readonly RoomManager _roomManager;
    private readonly IHubContext<GameHub> _hubContext;
    private readonly IServiceProvider _serviceProvider;   // ← вот это нужно

    public GameLoopService(
        ILogger<GameLoopService> logger,
        RoomManager roomManager,
        IHubContext<GameHub> hubContext,
        IServiceProvider serviceProvider)
    {
        _logger = logger;
        _roomManager = roomManager;
        _hubContext = hubContext;
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("GameLoopService started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var rooms = _roomManager.GetStartedRooms();

                foreach (var room in rooms)
                {
                    _logger.LogInformation("Обрабатываем комнату {RoomId}, IsStarted={IsStarted}, IsRunning={IsRunning}",
        room.Id, room.IsStarted, room.GameState?.IsRunning);

                    if (room.GameState is null || !room.GameState.IsRunning)
                        continue;
                    if (room.GameState is null || !room.GameState.IsRunning)
                        continue;

                    var state = room.GameState;
                    float dt = GameConstants.DeltaTime;

                    // 1. Двигаем биты игроков
                    MovePaddles(room, state, dt);

                    // 2. Двигаем бота
                    MoveBot(room, state, dt);

                    // 3. Двигаем шайбу
                    MovePuck(state, dt);

                    // 4. Отскок от стен
                    HandleWallCollisions(state);

                    // 5. Столкновения с битами
                    HandlePaddleCollisions(state);

                    // 6. Проверка окончания игры
                    if (state.ScoreLeft >= GameConstants.ScoreToWin || state.ScoreRight >= GameConstants.ScoreToWin)
                    {
                        state.IsRunning = false;
                        room.IsStarted = false;

                        // Создаём scope и сохраняем матч
                        try
                        {
                            using var scope = _serviceProvider.CreateScope();
                            var matchService = scope.ServiceProvider.GetRequiredService<MatchService>();
                            await matchService.SaveMatchAsync(room);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Failed to save match");
                        }

                        await _hubContext.Clients.Group(room.Id)
                            .SendAsync("GameOver", state, stoppingToken);

                        // Удаляем комнату через 3 секунды
                        _ = Task.Run(async () =>
                        {
                            await Task.Delay(3000);
                            _roomManager.RemoveRoom(room.Id);
                            _logger.LogInformation("Комната {RoomId} удалена после окончания игры", room.Id);
                        });
                    }
                    else
                    {
                        state.Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

                        await _hubContext.Clients.Group(room.Id)
                            .SendAsync("GameStateUpdate", state, stoppingToken);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in game loop");
            }

            await Task.Delay(33, stoppingToken);
        }
    }

    private void MovePaddles(RoomManager.Room room, GameState state, float dt)
    {
        foreach (var player in room.Players.Where(p => !p.IsBot))
        {
            if (!room.LastInputs.TryGetValue(player.ConnectionId, out var input))
                continue;

            var paddle = player.Side == 0 ? state.LeftPaddle : state.RightPaddle;

            float targetX = input.TargetX;
            float targetY = Math.Clamp(input.TargetY, -GameConstants.TableHalfHeight, GameConstants.TableHalfHeight);

            if (player.Side == 0)
                targetX = Math.Clamp(targetX, -GameConstants.TableHalfWidth, GameConstants.LeftPaddleMaxX);
            else
                targetX = Math.Clamp(targetX, GameConstants.RightPaddleMinX, GameConstants.TableHalfWidth);

            float dx = targetX - paddle.Position.X;
            float dy = targetY - paddle.Position.Y;

            paddle.Position.X += Math.Clamp(dx, -GameConstants.PaddleSpeed * dt, GameConstants.PaddleSpeed * dt);
            paddle.Position.Y += Math.Clamp(dy, -GameConstants.PaddleSpeed * dt, GameConstants.PaddleSpeed * dt);

            paddle.Velocity = new Vector2Dto(dx / dt, dy / dt); // dx, dy — на сколько сдвинули за кадр
        }
    }

    private void MoveBot(RoomManager.Room room, GameState state, float dt)
    {
        var bot = room.Players.FirstOrDefault(p => p.IsBot);
        if (bot is null) return;

        var botPaddle = bot.Side == 0 ? state.LeftPaddle : state.RightPaddle;
        float speed = GameConstants.PaddleSpeed * GameConstants.BotSpeedMultiplier;

        float targetX = state.Puck.Position.X;
        float targetY = state.Puck.Position.Y;

        targetY = Math.Clamp(targetY, -GameConstants.TableHalfHeight, GameConstants.TableHalfHeight);

        if (bot.Side == 0)
            targetX = Math.Clamp(targetX, -GameConstants.TableHalfWidth, GameConstants.LeftPaddleMaxX);
        else
            targetX = Math.Clamp(targetX, GameConstants.RightPaddleMinX, GameConstants.TableHalfWidth);

        float dx = targetX - botPaddle.Position.X;
        float dy = targetY - botPaddle.Position.Y;

        botPaddle.Position.X += Math.Clamp(dx, -speed * dt, speed * dt);
        botPaddle.Position.Y += Math.Clamp(dy, -speed * dt, speed * dt);

        botPaddle.Velocity = new Vector2Dto(dx / dt, dy / dt); // dx, dy — на сколько сдвинули за кадр
    }

    private void MovePuck(GameState state, float dt)
    {
        _logger.LogInformation("Puck Vel: ({VX:F2}, {VY:F2})", state.Puck.Velocity.X, state.Puck.Velocity.Y);

        // Применяем скорость
        state.Puck.Position.X += state.Puck.Velocity.X * dt;
        state.Puck.Position.Y += state.Puck.Velocity.Y * dt;

        // Небольшое трение
        state.Puck.Velocity.X *= GameConstants.Friction;
        state.Puck.Velocity.Y *= GameConstants.Friction;

        // Ограничение максимальной скорости
        float speed = MathF.Sqrt(state.Puck.Velocity.X * state.Puck.Velocity.X + state.Puck.Velocity.Y * state.Puck.Velocity.Y);
        if (speed > GameConstants.PuckMaxSpeed)
        {
            float scale = GameConstants.PuckMaxSpeed / speed;
            state.Puck.Velocity.X *= scale;
            state.Puck.Velocity.Y *= scale;
        }
    }

    private void HandleWallCollisions(GameState state)
    {
        float hw = GameConstants.TableHalfWidth;
        float hh = GameConstants.TableHalfHeight;
        float r = GameConstants.PuckRadius;
        float goalHalfH = GameConstants.GoalHalfHeight;

        // Верхняя и нижняя стены — всегда отскок
        if (state.Puck.Position.Y + r > hh)
        {
            state.Puck.Position.Y = hh - r;
            state.Puck.Velocity.Y = -state.Puck.Velocity.Y * GameConstants.WallRestitution;
        }
        else if (state.Puck.Position.Y - r < -hh)
        {
            state.Puck.Position.Y = -hh + r;
            state.Puck.Velocity.Y = -state.Puck.Velocity.Y * GameConstants.WallRestitution;
        }

        // Правая сторона
        if (state.Puck.Position.X + r > hw)
        {
            // Попала ли шайба в ворота по высоте?
            if (MathF.Abs(state.Puck.Position.Y) <= goalHalfH)
            {
                // Гол левому игроку
                state.ScoreLeft++;
                ResetPuck(state, direction: -1);
            }
            else
            {
                // Отскок от борта
                state.Puck.Position.X = hw - r;
                state.Puck.Velocity.X = -state.Puck.Velocity.X * GameConstants.WallRestitution;
            }
        }
        // Левая сторона
        else if (state.Puck.Position.X - r < -hw)
        {
            if (MathF.Abs(state.Puck.Position.Y) <= goalHalfH)
            {
                // Гол правому игроку
                state.ScoreRight++;
                ResetPuck(state, direction: 1);
            }
            else
            {
                // Отскок от борта
                state.Puck.Position.X = -hw + r;
                state.Puck.Velocity.X = -state.Puck.Velocity.X * GameConstants.WallRestitution;
            }
        }
    }

    private void ResetPuck(GameState state, int direction)
    {
        state.Puck.Position = new Vector2Dto(0f, 0f);
        state.Puck.Velocity = new Vector2Dto(
            direction * 4.5f,
            (Random.Shared.NextSingle() - 0.5f) * 3f
        );
    }
    private void HandlePaddleCollisions(GameState state)
    {
        CheckPaddleCollision(state, state.LeftPaddle);
        CheckPaddleCollision(state, state.RightPaddle);
    }

    private void CheckPaddleCollision(GameState state, PaddleState paddle)
    {
        float dx = state.Puck.Position.X - paddle.Position.X;
        float dy = state.Puck.Position.Y - paddle.Position.Y;
        float distance = MathF.Sqrt(dx * dx + dy * dy);
        float minDist = GameConstants.PaddleRadius + GameConstants.PuckRadius;

        if (distance >= minDist || distance < 0.0001f)
            return;

        // Нормаль столкновения
        float nx = dx / distance;
        float ny = dy / distance;

        // Выталкиваем шайбу из биты
        float overlap = minDist - distance;
        state.Puck.Position.X += nx * overlap;
        state.Puck.Position.Y += ny * overlap;

        // Относительная скорость (шайба - бита)
        float relVelX = state.Puck.Velocity.X - paddle.Velocity.X;
        float relVelY = state.Puck.Velocity.Y - paddle.Velocity.Y;

        float velAlongNormal = relVelX * nx + relVelY * ny;

        // Если шайба уже отдаляется — не обрабатываем
        if (velAlongNormal > 0)
            return;

        // Коэффициент отскока
        float restitution = GameConstants.PaddleRestitution; // лучше 0.85–1.05

        // Импульс
        float impulse = -(1f + restitution) * velAlongNormal;

        // Применяем импульс к шайбе
        state.Puck.Velocity.X += impulse * nx;
        state.Puck.Velocity.Y += impulse * ny;

        // Добавляем часть скорости биты (чтобы сильный удар разгонял шайбу)
        float pushFactor = 0.6f; // можно подкрутить 0.4–0.9
        state.Puck.Velocity.X += paddle.Velocity.X * pushFactor;
        state.Puck.Velocity.Y += paddle.Velocity.Y * pushFactor;

        // Ограничение максимальной скорости шайбы
        float speed = MathF.Sqrt(state.Puck.Velocity.X * state.Puck.Velocity.X + state.Puck.Velocity.Y * state.Puck.Velocity.Y);
        if (speed > GameConstants.PuckMaxSpeed)
        {
            float scale = GameConstants.PuckMaxSpeed / speed;
            state.Puck.Velocity.X *= scale;
            state.Puck.Velocity.Y *= scale;
        }
    }

}