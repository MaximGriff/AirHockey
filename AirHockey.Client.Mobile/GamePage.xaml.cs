using AirHockey.Client.Mobile.Drawable;

namespace AirHockey.Client.Mobile;

public partial class GamePage : ContentPage
{
    private readonly AirHockeyDrawable _drawable = new();

    public GamePage()
    {
        InitializeComponent();
        GameCanvas.Drawable = _drawable;
    }

    private void OnTouch(object? sender, TouchEventArgs e) { }
    private async void OnExitClicked(object sender, EventArgs e) => await Navigation.PopModalAsync();
}
