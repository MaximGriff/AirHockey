namespace AirHockey.Server.Services;

public static class GameConstants
{
    // Размеры стола
    public const float TableHalfWidth = 8f;
    public const float TableHalfHeight = 4.5f;

    // Размеры объектов
    public const float PaddleRadius = 0.55f;
    public const float PuckRadius = 0.35f;

    // Границы для бит
    public const float LeftPaddleMaxX = -0.3f;
    public const float RightPaddleMinX = 0.3f;

    // Физика
    public const float PaddleSpeed = 14f;
    public const float BotSpeedMultiplier = 0.65f;
    public const float PuckMaxSpeed = 18f;
    public const float WallRestitution = 0.95f;      // отскок от стен
    public const float PaddleRestitution = 1.2f;    // бита немного ускоряет шайбу
    public const float Friction = 0.998f;            // небольшое трение

    // Игра
    public const int ScoreToWin = 5;
    public const float DeltaTime = 0.033f;           // 30 тиков в секунду

    public const float GoalHalfHeight = 1.8f;   // половина высоты ворот
}
