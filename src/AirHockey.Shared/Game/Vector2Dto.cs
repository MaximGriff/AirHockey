

namespace AirHockey.Shared.Game
{
    public class Vector2Dto
    {
        public float X { get; set; }
        public float Y { get; set; }    

        public Vector2Dto() { }

        public Vector2Dto(float x, float y) 
        {
            X = x;
            Y = y;
        }
    }
}
