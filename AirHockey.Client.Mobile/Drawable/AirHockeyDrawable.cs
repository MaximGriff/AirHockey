using AirHockey.Shared.Game;

namespace AirHockey.Client.Mobile.Drawable;

public class AirHockeyDrawable : IDrawable
{
    public const float TableHalfWidth = 8.0f;
    public const float TableHalfHeight = 4.5f;
    public const float GoalHalfHeight = 1.8f;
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

        // Узкие ворота ровно по центру сверху и снизу
        float goalHalfPx = GoalHalfHeight * Scale;
        canvas.StrokeColor = Color.FromArgb("#FF006E");
        canvas.StrokeSize = 6;
        canvas.DrawLine(CenterX - goalHalfPx, top, CenterX + goalHalfPx, top);

        canvas.StrokeColor = Color.FromArgb("#00BBF9");
        canvas.DrawLine(CenterX - goalHalfPx, top + boardH, CenterX + goalHalfPx, top + boardH);


        if (State is null) return;

        int myScore = MySide == 0 ? State.ScoreLeft : State.ScoreRight;
        int enemyScore = MySide == 0 ? State.ScoreRight : State.ScoreLeft;

        canvas.FontColor = Color.FromArgb("#30363D");
        canvas.FontSize = 48;
        canvas.DrawString(enemyScore.ToString(), CenterX - 30, CenterY - boardH * 0.25f - 30, 60, 60, HorizontalAlignment.Center, VerticalAlignment.Center);
        canvas.DrawString(myScore.ToString(), CenterX - 30, CenterY + boardH * 0.25f - 30, 60, 60, HorizontalAlignment.Center, VerticalAlignment.Center);

        DrawEntity(canvas, State.LeftPaddle.Position, PaddleRadius, MySide == 0 ? "#00BBF9" : "#FF006E");
        DrawEntity(canvas, State.RightPaddle.Position, PaddleRadius, MySide == 1 ? "#00BBF9" : "#FF006E");
        DrawEntity(canvas, State.Puck.Position, PuckRadius, "#00F5D4");
    }

    private void DrawEntity(ICanvas canvas, Vector2Dto pos, float radius, string colorHex)
    {
        float sign = MySide == 0 ? -1f : 1f;
        float screenX = CenterX + (pos.Y * sign) * Scale;
        float screenY = CenterY + (pos.X * sign) * Scale;
        float r = radius * Scale;

        canvas.FillColor = Color.FromArgb(colorHex);
        canvas.FillCircle(screenX, screenY, r);
        canvas.StrokeColor = Colors.White;
        canvas.StrokeSize = 2;
        canvas.DrawCircle(screenX, screenY, r * 0.65f);
    }

    public (float TargetX, float TargetY) ScreenToServer(float touchX, float touchY)
    {
        float sign = MySide == 0 ? -1f : 1f;
        float targetY = ((touchX - CenterX) / Scale) * sign;
        float targetX = ((touchY - CenterY) / Scale) * sign;

        targetY = Math.Clamp(targetY, -TableHalfHeight + PaddleRadius, TableHalfHeight - PaddleRadius);
        targetX = MySide == 0
            ? Math.Clamp(targetX, -TableHalfWidth + PaddleRadius, LeftPaddleMaxX)
            : Math.Clamp(targetX, RightPaddleMinX, TableHalfWidth - PaddleRadius);

        return (targetX, targetY);
    }

}
