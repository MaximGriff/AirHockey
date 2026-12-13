namespace AirHockey.Server.Services;

public static class GameConstants
{
    // Размеры стола
    public const float TableHalfWidth = 8f;
    public const float TableHalfHeight = 4.5f;
    public const float GoalHalfHeight = 1.8f;

    // Размеры объектов
    public const float PaddleRadius = 0.55f;
    public const float PuckRadius = 0.35f;

    // Границы для бит
    public const float LeftPaddleMaxX = -1.3f;
    public const float RightPaddleMinX = 1.3f;

    // Физика
    // Физика (сбалансированная комфортная скорость)
    public const float PaddleSpeed = 12f;
    public const float BotSpeedMultiplier = 0.55f;
    public const float PuckMaxSpeed = 11f;          // было 18f — теперь шайба не улетает как пуля
    public const float WallRestitution = 0.85f;     // было 0.95f — чуть мягче отскок от бортов
    public const float PaddleRestitution = 0.65f;   // было 1.05f — без резкого разгона при каждом касании
    public const float Friction = 0.992f;           // было 0.998f — шайба плавнее замедляется
                                                    // небольшое трение

    // Игра
    public const int ScoreToWin = 5;
    public const float DeltaTime = 0.033f;           // 30 тиков в секунду
}
