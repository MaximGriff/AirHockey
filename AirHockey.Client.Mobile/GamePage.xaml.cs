using AirHockey.Client.Mobile.Drawable;
using AirHockey.Client.Mobile.Services;
using AirHockey.Shared.Game;

namespace AirHockey.Client.Mobile;

public partial class GamePage : ContentPage
{
    private readonly SignalRService _signalR;
    private readonly string _roomId;
    private readonly AirHockeyDrawable _drawable = new();
    private Vector2Dto _lastSentPos = new();

    public GamePage(SignalRService signalR, string roomId, int mySide, GameState initialState)
    {
        InitializeComponent();
        _signalR = signalR;
        _roomId = roomId;

        _drawable.MySide = mySide;
        _drawable.State = initialState;
        GameCanvas.Drawable = _drawable;

        _signalR.OnGameStateUpdated += OnStateReceived;
    }

    private void OnStateReceived(GameState state)
    {
        if (state.RoomId != _roomId) return;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            _drawable.State = state;
            GameCanvas.Invalidate();
        });
    }

    private DateTime _lastSendTime = DateTime.MinValue;

    private async void OnTouch(object? sender, TouchEventArgs e)
    {
        if (e.Touches.Length == 0 || _drawable.Scale <= 0) return;

        var touch = e.Touches[0];
        var serverPos = _drawable.ScreenToServer(touch.X, touch.Y);

        if (_drawable.State != null)
        {
            var myPaddle = _drawable.MySide == 0 ? _drawable.State.LeftPaddle : _drawable.State.RightPaddle;
            myPaddle.Position = serverPos;
            GameCanvas.Invalidate();
        }

        var now = DateTime.UtcNow;
        if ((now - _lastSendTime).TotalMilliseconds >= 33)
        {
            _lastSendTime = now;
            var vel = new Vector2Dto((serverPos.X - _lastSentPos.X) * 30f, (serverPos.Y - _lastSentPos.Y) * 30f);
            _lastSentPos = serverPos;
            await _signalR.SendPaddlePositionAsync(_roomId, serverPos, vel);
        }
    }

    private async void OnExitClicked(object sender, EventArgs e)
    {
        _signalR.OnGameStateUpdated -= OnStateReceived;
        await Navigation.PopModalAsync();
    }


}
