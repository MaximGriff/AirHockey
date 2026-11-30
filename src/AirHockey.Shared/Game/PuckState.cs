using System;
using System.Collections.Generic;
using System.Text;

namespace AirHockey.Shared.Game
{
    public class PuckState
    {
        public Vector2Dto Position { get; set; } = new();
        public Vector2Dto Velocity { get; set; } = new();
    }
}
