using AirHockey.Client.Mobile.Services;

namespace AirHockey.Client.Mobile;

public partial class StatsPage : ContentPage
{
    private readonly SignalRService _signalR;

    public StatsPage(SignalRService signalR)
    {
        InitializeComponent();
        _signalR = signalR;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        LeaderboardCollection.ItemsSource = await _signalR.GetLeaderboardAsync();
        MatchesCollection.ItemsSource = await _signalR.GetMatchHistoryAsync();
    }

    private async void OnCloseClicked(object sender, EventArgs e) => await Navigation.PopModalAsync();
}
