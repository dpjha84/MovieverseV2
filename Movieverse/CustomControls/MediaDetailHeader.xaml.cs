using AsyncAwaitBestPractices;
using CommunityToolkit.Mvvm.Input;
using System.Windows.Input;
using TMDbLib.Objects.Movies;
using TMDbLib.Objects.TvShows;

namespace Movieverse.CustomControls;

public partial class MediaDetailHeader : ContentView
{
    public static readonly BindableProperty MediaIdProperty = BindableProperty.Create(nameof(MediaId),
        typeof(int),
        typeof(MediaDetailHeader));

    public static readonly BindableProperty MediaProperty = BindableProperty.Create(nameof(Media),
        typeof(object),
        typeof(MediaDetailHeader));

    public static readonly BindableProperty TitleProperty = BindableProperty.Create(nameof(Title),
        typeof(string),
        typeof(MediaDetailHeader));

    public static readonly BindableProperty GenreTextProperty = BindableProperty.Create(nameof(GenreText),
        typeof(string),
        typeof(MediaDetailHeader));

    public static readonly BindableProperty EpisodeNumberProperty = BindableProperty.Create(nameof(EpisodeNumber),
        typeof(string),
        typeof(MediaDetailHeader));

    public static readonly BindableProperty YearProperty = BindableProperty.Create(nameof(Year),
        typeof(string),
        typeof(MediaDetailHeader));

    public static readonly BindableProperty ReleaseDateProperty = BindableProperty.Create(nameof(ReleaseDate),
        typeof(string),
        typeof(MediaDetailHeader));

    public static readonly BindableProperty DurationProperty = BindableProperty.Create(nameof(Duration),
        typeof(string),
        typeof(MediaDetailHeader));

    public static readonly BindableProperty OverviewProperty = BindableProperty.Create(nameof(Overview),
        typeof(string),
        typeof(MediaDetailHeader));

    public static readonly BindableProperty TaglineProperty = BindableProperty.Create(nameof(Tagline),
        typeof(string),
        typeof(MediaDetailHeader));

    public static readonly BindableProperty TmdbRatingProperty = BindableProperty.Create(nameof(TmdbRating),
        typeof(string),
        typeof(MediaDetailHeader));

    public static readonly BindableProperty ImageProperty = BindableProperty.Create(nameof(Image),
        typeof(string),
        typeof(MediaDetailHeader), "noposter");

    public static readonly BindableProperty BackdropProperty = BindableProperty.Create(nameof(Backdrop),
        typeof(string),
        typeof(MediaDetailHeader), "noposter");

    public static readonly BindableProperty ShareMediaProperty =
        BindableProperty.Create(nameof(ShareMedia), typeof(ICommand), typeof(MediaDetailHeader));

    public static readonly BindableProperty ImdbIdProperty = BindableProperty.Create(nameof(ImdbId),
        typeof(string),
        typeof(MediaDetailHeader));

    public static readonly BindableProperty ImdbRatingProperty = BindableProperty.Create(nameof(ImdbRating),
        typeof(string),
        typeof(MediaDetailHeader));

    public static readonly BindableProperty WatchlistIconSourceProperty = BindableProperty.Create(
        nameof(WatchlistIconSource),
        typeof(string),
        typeof(MediaDetailHeader));

    public static readonly BindableProperty HistoryIconSourceProperty = BindableProperty.Create(
        nameof(HistoryIconSource),
        typeof(string),
        typeof(MediaDetailHeader));

    public static readonly BindableProperty AddToWatchlistProperty =
    BindableProperty.Create(nameof(AddToWatchlist), typeof(ICommand), typeof(MediaDetailHeader));


    public static readonly BindableProperty AddToHistoryProperty =
        BindableProperty.Create(nameof(AddToHistory), typeof(ICommand), typeof(MediaDetailHeader));

    public static readonly BindableProperty GotoImdbProperty =
        BindableProperty.Create(nameof(GotoImdb), typeof(ICommand), typeof(MediaDetailHeader));

    public static readonly BindableProperty GotoTmdbProperty =
        BindableProperty.Create(nameof(GotoTmdb), typeof(ICommand), typeof(MediaDetailHeader));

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

    public ICommand AddToWatchlist
    {
        get => (ICommand)GetValue(AddToWatchlistProperty);
        set => SetValue(AddToWatchlistProperty, value);
    }

    public ICommand AddToHistory
    {
        get => (ICommand)GetValue(AddToHistoryProperty);
        set => SetValue(AddToHistoryProperty, value);
    }

    public ICommand GotoImdb
    {
        get => (ICommand)GetValue(GotoImdbProperty);
        set => SetValue(GotoImdbProperty, value);
    }

    public ICommand GotoTmdb
    {
        get => (ICommand)GetValue(GotoTmdbProperty);
        set => SetValue(GotoTmdbProperty, value);
    }

    public MediaDetailHeader()
    {
        InitializeComponent();
    }

    public object Media
    {
        get => GetValue(MediaProperty);
        set => SetValue(MediaProperty, value);
    }

    public string GenreText
    {
        get => (string)GetValue(GenreTextProperty);
        set => SetValue(GenreTextProperty, value);
    }

    public string EpisodeNumber
    {
        get => (string)GetValue(EpisodeNumberProperty);
        set => SetValue(EpisodeNumberProperty, value);
    }

    public string Tagline
    {
        get => (string)GetValue(TaglineProperty);
        set => SetValue(TaglineProperty, value);
    }

    public string Overview
    {
        get => (string)GetValue(OverviewProperty);
        set => SetValue(OverviewProperty, value);
    }

    public string Year
    {
        get => (string)GetValue(YearProperty);
        set => SetValue(YearProperty, value);
    }

    public string ReleaseDate
    {
        get => (string)GetValue(ReleaseDateProperty);
        set => SetValue(ReleaseDateProperty, value);
    }

    public string TmdbRating
    {
        get
        {
            var data = GetValue(TmdbRatingProperty);
            if (data == null) return string.Empty;

            // If it's already a formatted string from the VM, return it
            var strData = data.ToString();
            if (double.TryParse(strData, out var rating))
                return rating.ToString("0.0");

            return strData;
        }
        set => SetValue(TmdbRatingProperty, value);
    }

    public int MediaId
    {
        get => (int)GetValue(MediaIdProperty);
        set => SetValue(MediaIdProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Image
    {
        get => (string)GetValue(ImageProperty);
        set => SetValue(ImageProperty, value);
    }

    public string Backdrop
    {
        get => (string)GetValue(BackdropProperty);
        set => SetValue(BackdropProperty, value);
    }

    public ICommand ShareMedia
    {
        get => (ICommand)GetValue(ShareMediaProperty);
        set => SetValue(ShareMediaProperty, value);
    }

    public string Duration
    {
        get => (string)GetValue(DurationProperty);
        set => SetValue(DurationProperty, value);
    }

    private void BtnShare_OnClicked(object? sender, EventArgs e)
    {

        string type = string.Empty;
        switch (Media)
        {
            case Movie:
                type = $"movie/{MediaId}";
                break;
            case TvShow:
                type = $"tv/{MediaId}";
                break;
            case TvSeason:
                if (Media is TvSeason season)
                {
                    var tvId = season.Id;
                    type = $"tv/{tvId}/season/{season.SeasonNumber}";
                }
                break;
        }

        if (string.IsNullOrWhiteSpace(type)) return;

        Share.RequestAsync(new ShareTextRequest
        {
            Uri = $"https://www.themoviedb.org/{type}",
            Title = $"Share Media"
        }).SafeFireAndForget();
    }
    private void BtnHome_OnClicked(object? sender, EventArgs e)
    {
        Shell.Current.Navigation.PopToRootAsync(true).SafeFireAndForget();
        (Application.Current.MainPage as AppShell).SwitchtoTab(0);
    }
}