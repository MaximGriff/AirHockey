namespace AirHockey.Client.Mobile;

public partial class GamePage : ContentPage
{
    public GamePage() => InitializeComponent();

    private void OnTouch(object? sender, TouchEventArgs e) { }
    private async void OnExitClicked(object sender, EventArgs e) => await Navigation.PopModalAsync();
}
