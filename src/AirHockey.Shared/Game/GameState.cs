namespace AirHockey.Shared.Game;

public class GameState
{
    public string RoomId { get; set; } = string.Empty;
    public bool IsRunning { get; set; }
    public bool IsFinished { get; set; } // <-- Новое: матч окончен
    public int WinnerSide { get; set; } = -1; // <-- Новое: 0 (левый), 1 (правый), -1 (еще идет)

    public int ScoreLeft { get; set; }
    public int ScoreRight { get; set; }
    public PaddleState LeftPaddle { get; set; } = new() { Side = 0 };
    public PaddleState RightPaddle { get; set; } = new() { Side = 1 };
    public PuckState Puck { get; set; } = new();

    public long Timestamp { get; set; }
}
