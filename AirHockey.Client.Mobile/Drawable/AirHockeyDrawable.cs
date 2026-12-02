using AirHockey.Shared.Game;

namespace AirHockey.Client.Mobile.Drawable;

public class AirHockeyDrawable : IDrawable
{
    public const float ServerHalfLength = 8.0f; 
    public const float ServerHalfWidth = 5.0f;  
    public const float PaddleRadius = 0.8f;
    public const float PuckRadius = 0.5f;

    public GameState? State { get; set; }
    public int MySide { get; set; }

    public float Scale { get; private set; }
    public float CenterX { get; private set; }
    public float CenterY { get; private set; }

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.FillColor = Color.FromArgb("#0D1117");
        canvas.FillRectangle(dirtyRect);

        Scale = Math.Min(dirtyRect.Width / (ServerHalfWidth * 2), dirtyRect.Height / (ServerHalfLength * 2)) * 0.92f;
        CenterX = dirtyRect.Width / 2f;
        CenterY = dirtyRect.Height / 2f;

        float boardW = (ServerHalfWidth * 2) * Scale;
        float boardH = (ServerHalfLength * 2) * Scale;
        float left = CenterX - boardW / 2f;
        float top = CenterY - boardH / 2f;

        // Стол и неоновая рамка
        canvas.FillColor = Color.FromArgb("#161B22");
        canvas.FillRoundedRectangle(left, top, boardW, boardH, 16);
        canvas.StrokeColor = Color.FromArgb("#00F5D4");
        canvas.StrokeSize = 4;
        canvas.DrawRoundedRectangle(left, top, boardW, boardH, 16);

        // Центральная линия и круг
        canvas.StrokeColor = Color.FromArgb("#30363D");
        canvas.StrokeSize = 2;
        canvas.DrawLine(left, CenterY, left + boardW, CenterY);
        canvas.DrawCircle(CenterX, CenterY, 1.8f * Scale);

        // Ворота
        float goalW = 3.6f * Scale;
        canvas.StrokeColor = Color.FromArgb("#FF006E");
        canvas.StrokeSize = 6;
        canvas.DrawLine(CenterX - goalW / 2f, top, CenterX + goalW / 2f, top); // Верхние (соперник)
        canvas.StrokeColor = Color.FromArgb("#00BBF9");
        canvas.DrawLine(CenterX - goalW / 2f, top + boardH, CenterX + goalW / 2f, top + boardH); // Нижние (вы)

        if (State is null) return;

        // Счет
        int myScore = MySide == 0 ? State.ScoreLeft : State.ScoreRight;
        int enemyScore = MySide == 0 ? State.ScoreRight : State.ScoreLeft;

        canvas.FontColor = Color.FromArgb("#30363D");
        canvas.FontSize = 48;
        canvas.DrawString(enemyScore.ToString(), CenterX - 30, CenterY - boardH * 0.25f - 30, 60, 60, HorizontalAlignment.Center, VerticalAlignment.Center);
        canvas.DrawString(myScore.ToString(), CenterX - 30, CenterY + boardH * 0.25f - 30, 60, 60, HorizontalAlignment.Center, VerticalAlignment.Center);

        // Отрисовка бит и шайбы с переворотом координат под портретный экран
        DrawServerEntity(canvas, State.LeftPaddle.Position, PaddleRadius, MySide == 0 ? "#00BBF9" : "#FF006E");
        DrawServerEntity(canvas, State.RightPaddle.Position, PaddleRadius, MySide == 1 ? "#00BBF9" : "#FF006E");
        DrawServerEntity(canvas, State.Puck.Position, PuckRadius, "#00F5D4");
    }

    private void DrawServerEntity(ICanvas canvas, Vector2Dto serverPos, float radius, string hexColor)
    {
        // Если мы играем за Side 0 (слева), то X=-6 должен оказаться внизу экрана (+Y)
        float sign = MySide == 0 ? -1f : 1f;
        float screenX = CenterX + (serverPos.Y * sign) * Scale;
        float screenY = CenterY + (serverPos.X * sign) * Scale;
        float r = radius * Scale;

        canvas.FillColor = Color.FromArgb(hexColor);
        canvas.FillCircle(screenX, screenY, r);
        canvas.StrokeColor = Colors.White;
        canvas.StrokeSize = 2;
        canvas.DrawCircle(screenX, screenY, r * 0.65f);
    }

    // Перевод касания пальца обратно в координаты сервера
    public Vector2Dto ScreenToServer(float touchX, float touchY)
    {
        float sign = MySide == 0 ? -1f : 1f;
        float serverY = ((touchX - CenterX) / Scale) * sign;
        float serverX = ((touchY - CenterY) / Scale) * sign;

        // Ограничиваем игрока его половиной поля
        serverY = Math.Clamp(serverY, -ServerHalfWidth + PaddleRadius, ServerHalfWidth - PaddleRadius);
        if (MySide == 0)
            serverX = Math.Clamp(serverX, -ServerHalfLength + PaddleRadius, -PaddleRadius);
        else
            serverX = Math.Clamp(serverX, PaddleRadius, ServerHalfLength - PaddleRadius);

        return new Vector2Dto(serverX, serverY);
    }
}
