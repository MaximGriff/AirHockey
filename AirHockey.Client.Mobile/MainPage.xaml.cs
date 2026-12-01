
using AirHockey.Client.Mobile.Services;
using AirHockey.Shared.Enums;


namespace AirHockey.Client.Mobile;

public partial class MainPage : ContentPage
{
    private readonly SignalRService _signalR = new();

    public MainPage()
    {
        InitializeComponent();
        _signalR.OnRoomsUpdated += () => MainThread.BeginInvokeOnMainThread(async () => await LoadRoomsAsync());
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _signalR.ConnectAsync();
        await LoadRoomsAsync();
    }

    private async Task LoadRoomsAsync()
    {
        RoomsCollection.ItemsSource = await _signalR.GetRoomsAsync();
        RoomsRefreshView.IsRefreshing = false;
    }

    private async void OnRefreshRooms(object sender, EventArgs e) => await LoadRoomsAsync();

    [Obsolete]
    private async void OnCreateBotGameClicked(object sender, EventArgs e)
    {
        var nick = string.IsNullOrWhiteSpace(NicknameEntry.Text) ? "Player" : NicknameEntry.Text;
        var room = await _signalR.CreateRoomAsync($"Матч {nick}", GameMode.PlayerVsBot, nick);
        if (room != null)
            await DisplayAlert("Готово", $"Комната с ботом '{room.Name}' создана!", "К столу");
    }

    [Obsolete]
    private async void OnCreatePvpGameClicked(object sender, EventArgs e)
    {
        var nick = string.IsNullOrWhiteSpace(NicknameEntry.Text) ? "Player" : NicknameEntry.Text;
        var room = await _signalR.CreateRoomAsync($"Стол {nick}", GameMode.PlayerVsPlayer, nick);
        if (room != null)
            await DisplayAlert("Ожидание", $"Комната '{room.Name}' создана. Ждем соперника...", "ОК");
    }

    [Obsolete]
    private async void OnJoinClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is string roomId)
        {
            var nick = string.IsNullOrWhiteSpace(NicknameEntry.Text) ? "Player" : NicknameEntry.Text;
            var room = await _signalR.JoinRoomAsync(roomId, nick);
            if (room != null)
                await DisplayAlert("Успех", $"Вы вошли в комнату {room.Name}", "Играть");
        }
    }
}


