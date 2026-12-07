using AirHockey.Client.Mobile.Services;

namespace AirHockey.Client.Mobile;

public partial class MainPage : ContentPage
{
    private readonly SignalRService _signalR = new();

    public MainPage() => InitializeComponent();

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ConnectAndLoadAsync();
    }

    private async Task ConnectAndLoadAsync()
    {
        try
        {
            await _signalR.ConnectAsync(IpEntry.Text);
            StatusLabel.Text = $"Подключено: {_signalR.ServerUrl}";
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Ошибка сети: {ex.Message}";
        }
    }

    private void OnStatsClicked(object sender, EventArgs e) { }
    private async void OnReconnectClicked(object sender, EventArgs e) => await ConnectAndLoadAsync();
    private void OnRefreshRooms(object sender, EventArgs e) => RoomsRefreshView.IsRefreshing = false;
    private void OnJoinClicked(object sender, EventArgs e) { }
    private void OnCreateBotClicked(object sender, EventArgs e) { }
    private void OnCreatePvpClicked(object sender, EventArgs e) { }
}
