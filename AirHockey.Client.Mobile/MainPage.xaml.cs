namespace AirHockey.Client.Mobile;

public partial class MainPage : ContentPage
{
    public MainPage() => InitializeComponent();

    private void OnStatsClicked(object sender, EventArgs e) { }
    private void OnReconnectClicked(object sender, EventArgs e) { }
    private void OnRefreshRooms(object sender, EventArgs e) => RoomsRefreshView.IsRefreshing = false;
    private void OnJoinClicked(object sender, EventArgs e) { }
    private void OnCreateBotClicked(object sender, EventArgs e) { }
    private void OnCreatePvpClicked(object sender, EventArgs e) { }
}
