using Movieverse.Helpers;

namespace Movieverse.CustomControls;

public partial class BackButton : ContentView
{
    public BackButton()
    {
        InitializeComponent();
    }
    public void BtnBack_OnClicked(object? sender, EventArgs e)
    {
        Shell.Current.GoToAsync("..", true).FireAndForget();
    }
}