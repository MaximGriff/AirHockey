using AirHockey.Client.Mobile.Services;

namespace AirHockey.Client.Mobile;

public partial class StatsPage : ContentPage
{
    private readonly SignalRService _signalR;
    private readonly string _currentNickname;
    private readonly LocalDatabaseService _localDb = new();

    public StatsPage(SignalRService signalR, string currentNickname)
    {
        InitializeComponent();
        _signalR = signalR;
        _currentNickname = string.IsNullOrWhiteSpace(currentNickname) ? "Player" : currentNickname.Trim();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            // Получаем свежие данные с сервера и сохраняем в локальную БД
            var top = await _signalR.GetLeaderboardAsync();
            var matches = await _signalR.GetMatchHistoryAsync();

            await _localDb.SaveLeaderboardAsync(top);
            await _localDb.SaveUserMatchesAsync(_currentNickname, matches);

            LeaderboardCollection.ItemsSource = top;
            MatchesCollection.ItemsSource = await _localDb.GetCachedMatchesAsync();
        }
        catch
        {
            // Если сервер недоступен — загружаем сохранённую историю из SQLite
            LeaderboardCollection.ItemsSource = await _localDb.GetCachedLeaderboardAsync();
            MatchesCollection.ItemsSource = await _localDb.GetCachedMatchesAsync();
        }
    }

    private async void OnCloseClicked(object sender, EventArgs e) => await Navigation.PopModalAsync();
}
