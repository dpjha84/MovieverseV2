using AsyncAwaitBestPractices;
using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Movieverse.Models;

namespace Movieverse.PageModels;

public abstract partial class DetailViewModel : BasePageModel
{
	[ObservableProperty] string _historyIconSource = "history";
	[ObservableProperty] string _watchlistIconSource = "bookmark";

	protected DetailViewModel(TmdbService tmdbService, IConnectivity connectivity, OClient oClient, StorageService storageService)
		: base(tmdbService, connectivity, oClient, storageService)
	{
	}

	protected abstract WatchableVisualMedia CreateWatchableMedia();

	[RelayCommand]
	private void AddToWatchlist()
	{
		var media = CreateWatchableMedia();
		if (!_storageService.IsWatchlist(media.Id, media.MediaType))
		{
			_storageService.AddToWatchList(media);
			WatchlistIconSource = "bookmark_filled";
			ShowSnackBar($"'{media.Name}' added to watchlist");
		}
		else
		{
			_storageService.RemoveFromWatchList(media);
			WatchlistIconSource = "bookmark";
			//BtnBookmark.Source = "bookmark";
			ShowSnackBar($"'{media.Name}' removed from watchlist");
		}

		Globals.WatchlistReloadRequired = true;
	}

	private void ShowSnackBar(string message)
	{
		var cancellationTokenSource = new CancellationTokenSource();

		var snackbarOptions = new SnackbarOptions
		{
			//TextColor = Application.Current.RequestedTheme == AppTheme.Light
			//	? GetResource("LabelText") as Color
			//	: GetResource("LabelTextDark") as Color,

			//ActionButtonTextColor = Application.Current.RequestedTheme == AppTheme.Light
			//	? GetResource("Primary") as Color
			//	: GetResource("PrimaryDark") as Color,
			//CornerRadius = new CornerRadius(30)
		};

		var snackBar = Snackbar.Make(message,
			actionButtonText: "See List",
			   action: () => { ((AppShell)App.Current.MainPage).SwitchtoTab(1); },
			visualOptions: snackbarOptions);

		snackBar.Show(cancellationTokenSource.Token);
	}

	protected object GetResource(string v)
	{
		var hasValue = Application.Current.Resources.TryGetValue(v, out var primaryColor);
		return primaryColor;
	}

	[RelayCommand]
	protected void AddToHistory()
	{
		var media = CreateWatchableMedia();
		if (!_storageService.IsHistory(media.Id, media.MediaType))
		{
			_storageService.AddToHistory(media);
			HistoryIconSource = "history_filled";
			ShowSnackBar($"'{media.Name}' added to history");
		}
		else
		{
			_storageService.RemoveFromHistory(media);
			HistoryIconSource = "history";
			//BtnBookmark.Source = "bookmark";
			ShowSnackBar($"'{media.Name}' removed from history");
		}

		Globals.WatchlistReloadRequired = true;
	}

	[RelayCommand]
	private void GoToTmdb()
	{
		//Browser.Default.OpenAsync($"https://www.themoviedb.org/movie/{Media.Id}", BrowserLaunchMode.SystemPreferred)
		//	.SafeFireAndForget();
	}

	[RelayCommand]
	private void GoToImdb()
	{
		//if (!string.IsNullOrWhiteSpace(Media.ImdbId))
		//	Browser.Default.OpenAsync($"https://www.imdb.com/title/{Media.ImdbId}", BrowserLaunchMode.SystemPreferred)
		//		.SafeFireAndForget();
	}
}