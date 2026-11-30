using System;
using System.Collections.Generic;
using System.Text;

namespace AirHockey.Shared.Game
{
    public class GameState
    {
        public string RoomId { get; set; } = string.Empty;
        public bool IsRunning { get; set; }
        public int ScoreLeft { get; set; }
        public int ScoreRight { get; set; }
        public PaddleState LeftPaddle { get; set; } = new() { Side = 0 };
        public PaddleState RightPaddle { get; set; } = new() { Side = 1 };
        public PuckState Puck { get; set; } = new();

        public long Timestamp { get; set; } // Для интерполяции на клиенте

    }
}
