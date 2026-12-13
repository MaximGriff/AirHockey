using AirHockey.Server.Hubs;
using AirHockey.Shared.Game;
using Microsoft.AspNetCore.SignalR;
using static AirHockey.Server.Services.RoomManager;

namespace AirHockey.Server.Services;

public class GameLoopService : BackgroundService
{
    private readonly RoomManager _roomManager;
    private readonly IHubContext<GameHub> _hubContext;
    private readonly ILogger<GameLoopService> _logger;
    private readonly IServiceProvider _serviceProvider;
    //private readonly MatchService _matchService;

    public GameLoopService(
        RoomManager roomManager,
        IHubContext<GameHub> hubContext,
        ILogger<GameLoopService> logger,
        //MatchService matchService,
        IServiceProvider serviceProvider)
    {
        _roomManager = roomManager;
        _hubContext = hubContext;
        _logger = logger;
        //_matchService = matchService;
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

                        using var scope = _serviceProvider.CreateScope();
                        var matchService = scope.ServiceProvider.GetRequiredService<MatchService>();
                        await matchService.SaveMatchAsync(room);

                        await _hubContext.Clients.Group(room.Id)
                            .SendAsync("GameOver", state, stoppingToken);

                        // Удаляем завершённую комнату, чтобы она не висела в списке
                        _roomManager.RemoveRoom(room.Id);
                    }

                    // Обновляем timestamp и рассылаем
                    state.Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

                    _logger.LogInformation("Sending GameState to room {RoomId}. Puck X={X}", room.Id, state.Puck.Position.X);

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

            float prevX = paddle.Position.X;
            float prevY = paddle.Position.Y;

            float dx = targetX - paddle.Position.X;
            float dy = targetY - paddle.Position.Y;

            paddle.Position.X += Math.Clamp(dx, -GameConstants.PaddleSpeed * dt, GameConstants.PaddleSpeed * dt);
            paddle.Position.Y += Math.Clamp(dy, -GameConstants.PaddleSpeed * dt, GameConstants.PaddleSpeed * dt);

            paddle.Velocity.X = (paddle.Position.X - prevX) / dt;
            paddle.Velocity.Y = (paddle.Position.Y - prevY) / dt;
        }
    }

    private void MoveBot(RoomManager.Room room, GameState state, float dt)
    {
        var bot = room.Players.FirstOrDefault(p => p.IsBot);
        if (bot is null) return;

        var botPaddle = bot.Side == 0 ? state.LeftPaddle : state.RightPaddle;
        float speed = GameConstants.PaddleSpeed * GameConstants.BotSpeedMultiplier;

        float targetX = state.Puck.Position.X;
        float targetY = Math.Clamp(state.Puck.Position.Y, -GameConstants.TableHalfHeight, GameConstants.TableHalfHeight);

        if (bot.Side == 0)
            targetX = Math.Clamp(targetX, -GameConstants.TableHalfWidth, GameConstants.LeftPaddleMaxX);
        else
            targetX = Math.Clamp(targetX, GameConstants.RightPaddleMinX, GameConstants.TableHalfWidth);

        float prevX = botPaddle.Position.X;
        float prevY = botPaddle.Position.Y;

        float dx = targetX - botPaddle.Position.X;
        float dy = targetY - botPaddle.Position.Y;

        botPaddle.Position.X += Math.Clamp(dx, -speed * dt, speed * dt);
        botPaddle.Position.Y += Math.Clamp(dy, -speed * dt, speed * dt);

        botPaddle.Velocity.X = (botPaddle.Position.X - prevX) / dt;
        botPaddle.Velocity.Y = (botPaddle.Position.Y - prevY) / dt;
    }

    private void MovePuck(GameState state, float dt)
    {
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
        float gh = GameConstants.GoalHalfHeight;
        float r = GameConstants.PuckRadius;

        // Верхняя и нижняя стены — обычный отскок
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

        bool inGoalZone = MathF.Abs(state.Puck.Position.Y) <= gh;

        if (state.Puck.Position.X + r > hw)
        {
            if (inGoalZone)
            {
                state.ScoreLeft++;
                ResetPuck(state, direction: -1);
            }
            else
            {
                // Отскок от лицевого борта рядом с воротами
                state.Puck.Position.X = hw - r;
                state.Puck.Velocity.X = -state.Puck.Velocity.X * GameConstants.WallRestitution;
            }
        }
        else if (state.Puck.Position.X - r < -hw)
        {
            if (inGoalZone)
            {
                state.ScoreRight++;
                ResetPuck(state, direction: 1);
            }
            else
            {
                // Отскок от лицевого борта рядом с воротами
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

        if (distance < minDist && distance > 0.0001f)
        {
            float nx = dx / distance;
            float ny = dy / distance;

            // Выталкиваем шайбу чуть дальше границы касания (+0.02f), чтобы не залипала на следующем кадре
            float overlap = (minDist - distance) + 0.02f;
            state.Puck.Position.X += nx * overlap;
            state.Puck.Position.Y += ny * overlap;

            // Относительная скорость шайбы относительно движущейся биты
            float relVelX = state.Puck.Velocity.X - paddle.Velocity.X;
            float relVelY = state.Puck.Velocity.Y - paddle.Velocity.Y;

            float velAlongNormal = relVelX * nx + relVelY * ny;

            if (velAlongNormal < 0)
            {
                float restitution = GameConstants.PaddleRestitution;
                float impulse = -(1f + restitution) * velAlongNormal;

                state.Puck.Velocity.X += impulse * nx;
                state.Puck.Velocity.Y += impulse * ny;
            }
            else
            {
                // Если бита догнала шайбу сзади — придаём минимальный толчок вперёд
                state.Puck.Velocity.X += nx * 4f;
                state.Puck.Velocity.Y += ny * 4f;
            }
        }
    }


}