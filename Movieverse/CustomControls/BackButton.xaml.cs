using AsyncAwaitBestPractices;

namespace Movieverse.CustomControls;

public partial class BackButton : ContentView
{
	public BackButton()
	{
		InitializeComponent();
	}
public void BtnBack_OnClicked(object? sender, EventArgs e)
    {
        Shell.Current.GoToAsync("..", true).SafeFireAndForget();
        //((AppShell)App.Current.MainPage).SwitchtoTab(0);
    }
}