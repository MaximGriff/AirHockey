using AirHockey.Client.Mobile.Services;
using AirHockey.Shared.Enums;
using AirHockey.Shared.Models;

namespace AirHockey.Client.Mobile;

public partial class MainPage : ContentPage
{
    private readonly SignalRService _signalR = new();
    private string? _currentRoomId;
    private int _mySide;

    private bool _isGameOpen;

    public MainPage()
    {
        InitializeComponent();

        _signalR.OnRoomUpdated += room => MainThread.BeginInvokeOnMainThread(async () =>
        {
            await LoadRoomsAsync();
        });

        _signalR.OnGameStarted += state => MainThread.BeginInvokeOnMainThread(async () =>
        {
            if (!_isGameOpen && _currentRoomId == state.RoomId)
            {
                _isGameOpen = true;
                await Navigation.PushModalAsync(new GamePage(_signalR, state.RoomId, _mySide, state));
            }
        });
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _isGameOpen = false;
        _currentRoomId = null;
        await _signalR.ConnectAsync();
        await LoadRoomsAsync();
    }

    private async Task LoadRoomsAsync()
    {
        RoomsCollection.ItemsSource = await _signalR.GetRoomsAsync();
        RoomsRefreshView.IsRefreshing = false;
    }

    private async void OnRefreshRooms(object sender, EventArgs e) => await LoadRoomsAsync();

    private async void OnCreateBotGameClicked(object sender, EventArgs e)
    {
        var nick = string.IsNullOrWhiteSpace(NicknameEntry.Text) ? "Player" : NicknameEntry.Text;
        var room = await _signalR.CreateRoomAsync($"Матч {nick}", GameMode.PlayerVsBot, nick);
        if (room != null)
        {
            _currentRoomId = room.Id;
            _mySide = 0;
            await _signalR.StartGameAsync(room.Id);
        }
    }

    private async void OnCreatePvpGameClicked(object sender, EventArgs e)
    {
        var nick = string.IsNullOrWhiteSpace(NicknameEntry.Text) ? "Player" : NicknameEntry.Text;
        _mySide = 0;
        var room = await _signalR.CreateRoomAsync($"Стол {nick}", GameMode.PlayerVsPlayer, nick);
        if (room != null)
        {
            _currentRoomId = room.Id;
            NicknameEntry.Text = string.Empty;
            NicknameEntry.Placeholder = $"Ожидание соперника ({room.Name})...";
        }
    }

    private async void OnJoinClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is string roomId)
        {
            var nick = string.IsNullOrWhiteSpace(NicknameEntry.Text) ? "Player" : NicknameEntry.Text;
            _currentRoomId = roomId;
            _mySide = 1;

            var room = await _signalR.JoinRoomAsync(roomId, nick);
            if (room == null)
            {
                _currentRoomId = null;
                await DisplayAlert("Ошибка", "Не удалось войти в комнату", "ОК");
            }
        }
    }
}
