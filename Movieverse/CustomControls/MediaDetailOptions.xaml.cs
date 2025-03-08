using CommunityToolkit.Mvvm.Input;

namespace Movieverse.CustomControls;

public partial class MediaDetailOptions : ContentView
{
    public static readonly BindableProperty MediaIdProperty = BindableProperty.Create(nameof(MediaId),
        typeof(int),
        typeof(MediaDetailHeader));

    public static readonly BindableProperty TmdbRatingProperty = BindableProperty.Create(nameof(TmdbRating),
        typeof(string),
        typeof(MediaDetailHeader));

    public static readonly BindableProperty ImdbIdProperty = BindableProperty.Create(nameof(ImdbId),
        typeof(string),
        typeof(MediaDetailHeader));

    public static readonly BindableProperty ImdbRatingProperty = BindableProperty.Create(nameof(ImdbRating),
        typeof(string),
        typeof(MediaDetailHeader));

    public static readonly BindableProperty WatchlistIconSourceProperty = BindableProperty.Create(
        nameof(WatchlistIconSource),
        typeof(string),
        typeof(MediaDetailOptions));

    public static readonly BindableProperty HistoryIconSourceProperty = BindableProperty.Create(
        nameof(HistoryIconSource),
        typeof(string),
        typeof(MediaDetailOptions));

    public static readonly BindableProperty AddToWatchlistProperty =
        BindableProperty.Create(nameof(AddToWatchlist), typeof(RelayCommand), typeof(MediaDetailOptions));

    public static readonly BindableProperty AddToHistoryProperty =
        BindableProperty.Create(nameof(AddToHistory), typeof(RelayCommand), typeof(MediaDetailOptions));

    public static readonly BindableProperty GotoImdbProperty =
        BindableProperty.Create(nameof(GotoImdb), typeof(RelayCommand), typeof(MediaDetailOptions));

    public static readonly BindableProperty GotoTmdbProperty =
        BindableProperty.Create(nameof(GotoTmdb), typeof(RelayCommand), typeof(MediaDetailOptions));

    public MediaDetailOptions()
    {
        //InitializeComponent();
    }

    //public MovieDetailPageMedia Media
    //{
    //	get => (MovieDetailPageMedia)GetValue(MediaProperty);
    //	set => SetValue(MediaProperty, value);
    //}

    public int MediaId
    {
        get => (int)GetValue(MediaIdProperty);
        set => SetValue(MediaIdProperty, value);
    }

    public string TmdbRating
    {
        get
        {
            var data = GetValue(TmdbRatingProperty);
            return double.TryParse(data?.ToString(), out var rating) ? rating.ToString("0.0") : string.Empty;
        }

        set => SetValue(TmdbRatingProperty, value);
    }


    public string ImdbId
    {
        get => (string)GetValue(ImdbIdProperty);
        set => SetValue(ImdbIdProperty, value);
    }

    public string ImdbRating
    {
        get => (string)GetValue(ImdbRatingProperty);
        set => SetValue(ImdbRatingProperty, value);
    }

    public string WatchlistIconSource
    {
        get => (string)GetValue(WatchlistIconSourceProperty);
        set => SetValue(WatchlistIconSourceProperty, value);
    }

    public string HistoryIconSource
    {
        get => (string)GetValue(HistoryIconSourceProperty);
        set => SetValue(HistoryIconSourceProperty, value);
    }

    public RelayCommand AddToWatchlist
    {
        get => (RelayCommand)GetValue(AddToWatchlistProperty);
        set => SetValue(AddToWatchlistProperty, value);
    }

    public RelayCommand AddToHistory
    {
        get => (RelayCommand)GetValue(AddToHistoryProperty);
        set => SetValue(AddToHistoryProperty, value);
    }

    public RelayCommand GotoImdb
    {
        get => (RelayCommand)GetValue(GotoImdbProperty);
        set => SetValue(GotoImdbProperty, value);
    }

    public RelayCommand GotoTmdb
    {
        get => (RelayCommand)GetValue(GotoTmdbProperty);
        set => SetValue(GotoTmdbProperty, value);
    }

    //[RelayCommand]
    //private void GoToTmdb()
    //{
    //	Browser.Default.OpenAsync($"https://www.themoviedb.org/movie/{MediaId}", BrowserLaunchMode.SystemPreferred).SafeFireAndForget();
    //}
    //[RelayCommand]
    //private void GoToImdb()
    //{
    //	if(!string.IsNullOrWhiteSpace(ImdbId))
    //		Browser.Default.OpenAsync($"https://www.imdb.com/title/{ImdbId}", BrowserLaunchMode.SystemPreferred).SafeFireAndForget();
    //}
}