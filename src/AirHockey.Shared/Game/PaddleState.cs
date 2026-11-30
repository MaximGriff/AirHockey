using System;
using System.Collections.Generic;
using System.Text;

namespace AirHockey.Shared.Game
{
    public class PaddleState
    {
        public int Side { get; set; } // 0 - левая, 1 - правая
        public Vector2Dto Position { get; set; } = new();
        public Vector2Dto Velocity { get; set; } = new();

    }
}
