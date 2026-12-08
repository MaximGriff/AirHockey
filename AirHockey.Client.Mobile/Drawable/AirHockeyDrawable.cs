using AirHockey.Shared.Game;

namespace AirHockey.Client.Mobile.Drawable;

public class AirHockeyDrawable : IDrawable
{
    public const float TableHalfWidth = 8.0f;
    public const float TableHalfHeight = 4.5f;
    public const float PaddleRadius = 0.55f;
    public const float PuckRadius = 0.35f;
    public const float LeftPaddleMaxX = -1.3f;
    public const float RightPaddleMinX = 1.3f;

    public GameState? State { get; set; }
    public int MySide { get; set; }
    public float Scale { get; private set; }
    public float CenterX { get; private set; }
    public float CenterY { get; private set; }

    public virtual void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.FillColor = Color.FromArgb("#0D1117");
        canvas.FillRectangle(dirtyRect);

        Scale = Math.Min(dirtyRect.Width / (TableHalfHeight * 2), dirtyRect.Height / (TableHalfWidth * 2)) * 0.92f;
        CenterX = dirtyRect.Width / 2f;
        CenterY = dirtyRect.Height / 2f;

        float boardW = (TableHalfHeight * 2) * Scale;
        float boardH = (TableHalfWidth * 2) * Scale;
        float left = CenterX - boardW / 2f;
        float top = CenterY - boardH / 2f;

        canvas.FillColor = Color.FromArgb("#161B22");
        canvas.FillRoundedRectangle(left, top, boardW, boardH, 16);
        canvas.StrokeColor = Color.FromArgb("#00F5D4");
        canvas.StrokeSize = 4;
        canvas.DrawRoundedRectangle(left, top, boardW, boardH, 16);

        canvas.StrokeColor = Color.FromArgb("#30363D");
        canvas.StrokeSize = 2;
        canvas.DrawLine(left, CenterY, left + boardW, CenterY);
        canvas.DrawCircle(CenterX, CenterY, 1.5f * Scale);
    }
}
