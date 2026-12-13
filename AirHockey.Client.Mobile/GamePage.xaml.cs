using AirHockey.Client.Mobile.Drawable;
using AirHockey.Client.Mobile.Services;
using AirHockey.Shared.Game;

namespace AirHockey.Client.Mobile;

public partial class GamePage : ContentPage
{
    private readonly SignalRService _signalR;
    private readonly string _roomId;
    private readonly AirHockeyDrawable _drawable = new();
    private DateTime _lastSendTime = DateTime.MinValue;
    private int _lastTotalScore;
    private bool _isClosing;

    public GamePage(SignalRService signalR, string roomId, int mySide, GameState initialState)
    {
        InitializeComponent();
        _signalR = signalR;
        _roomId = roomId;

        _drawable.MySide = mySide;
        _drawable.State = initialState;
        GameCanvas.Drawable = _drawable;

        _signalR.OnGameStateUpdated += OnStateUpdated;
        _signalR.OnGameOver += OnGameOver;
        _signalR.OnOpponentLeft += OnOpponentLeft;
    }

    private void OnStateUpdated(GameState state)
    {
        if (state.RoomId != _roomId || _isClosing) return;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            int totalScore = state.ScoreLeft + state.ScoreRight;
            if (totalScore > _lastTotalScore)
            {
                _lastTotalScore = totalScore;
                try { HapticFeedback.Default.Perform(HapticFeedbackType.LongPress); } catch { }
            }

            _drawable.State = state;
            GameCanvas.Invalidate();
        });
    }

    private void OnGameOver(GameState finalState)
    {
        if (finalState.RoomId != _roomId || _isClosing) return;
        _isClosing = true;

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            Unsubscribe();
            bool isWin = (_drawable.MySide == 0 && finalState.ScoreLeft > finalState.ScoreRight) ||
                         (_drawable.MySide == 1 && finalState.ScoreRight > finalState.ScoreLeft);

            await DisplayAlertAsync(isWin ? "ПОБЕДА!" : "ПОРАЖЕНИЕ",
                $"Финальный счет: {finalState.ScoreLeft} : {finalState.ScoreRight}", "В лобби");
            await Navigation.PopModalAsync();
        });
    }

    private async void OnTouch(object? sender, TouchEventArgs e)
    {
        if (e.Touches.Length == 0 || _drawable.Scale <= 0) return;

        var touch = e.Touches[0];
        var (targetX, targetY) = _drawable.ScreenToServer(touch.X, touch.Y);

        var now = DateTime.UtcNow;
        if ((now - _lastSendTime).TotalMilliseconds >= 33)
        {
            _lastSendTime = now;
            await _signalR.SendInputAsync(targetX, targetY);
        }
    }

    private void OnOpponentLeft()
    {
        if (_isClosing) return;
        _isClosing = true;

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            Unsubscribe();
            await DisplayAlert("Матч прерван", "Соперник покинул игру", "В лобби");
            await Navigation.PopModalAsync();
        });
    }

    private async void OnExitClicked(object sender, EventArgs e)
    {
        if (_isClosing) return;
        _isClosing = true;
        Unsubscribe();
        await _signalR.LeaveGameAsync();
        await Navigation.PopModalAsync();
    }

    private void Unsubscribe()
    {
        _signalR.OnGameStateUpdated -= OnStateUpdated;
        _signalR.OnGameOver -= OnGameOver;
        _signalR.OnOpponentLeft -= OnOpponentLeft;
    }
}
