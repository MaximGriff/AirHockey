using AirHockey.Client.Mobile.Services;
using AirHockey.Shared.Enums;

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
            if (_currentRoomId == room.Id && _mySide == 0 && room.PlayersCount == 2 && !room.IsStarted)
                await _signalR.StartGameAsync(room.Id);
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
        await ConnectAndLoadAsync();
    }


    private async Task ConnectAndLoadAsync()
    {
        try
        {
            await _signalR.ConnectAsync(IpEntry.Text);
            StatusLabel.Text = $"Подключено: {_signalR.ServerUrl}";
            await LoadRoomsAsync();
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Ошибка сети: {ex.Message}";
        }
    }

    private async Task LoadRoomsAsync()
    {
        try
        {
            var rooms = await _signalR.GetRoomsAsync();
            // Не показываем создателю его собственную комнату, пока он ждёт соперника
            if (!string.IsNullOrEmpty(_currentRoomId))
            {
                rooms = rooms.Where(r => r.Id != _currentRoomId).ToList();
            }
            RoomsCollection.ItemsSource = rooms;
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Не удалось обновить комнаты: {ex.Message}";
        }
        finally
        {
            RoomsRefreshView.IsRefreshing = false;
        }
    }


    private async void OnStatsClicked(object sender, EventArgs e) =>
    await Navigation.PushModalAsync(new StatsPage(_signalR, NicknameEntry.Text));

    private async void OnReconnectClicked(object sender, EventArgs e) => await ConnectAndLoadAsync();
    private async void OnRefreshRooms(object sender, EventArgs e) => await LoadRoomsAsync();

    private async void OnCreateBotClicked(object sender, EventArgs e)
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

    private async void OnCreatePvpClicked(object sender, EventArgs e)
    {
        var nick = string.IsNullOrWhiteSpace(NicknameEntry.Text) ? "Player" : NicknameEntry.Text;
        _mySide = 0;
        var room = await _signalR.CreateRoomAsync($"Стол {nick}", GameMode.PlayerVsPlayer, nick);
        if (room != null)
        {
            _currentRoomId = room.Id;
            StatusLabel.Text = $"Ожидание соперника в комнате '{room.Name}'...";
            await LoadRoomsAsync(); // Сразу уберёт свою комнату из списка с кнопкой «Войти»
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
                await DisplayAlertAsync("Ошибка", "Комната недоступна", "ОК");
            }
        }
    }
}
