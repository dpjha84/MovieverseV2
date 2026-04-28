using Movieverse.Helpers;
using Movieverse.Models;
using System.Windows.Input;
using TMDbLib.Objects.Movies;
using TMDbLib.Objects.TvShows;

namespace Movieverse.CustomControls;

public partial class MediaDetailHeader : ContentView
{
    // -------------------------------------------------------------------------
    // Existing bindable properties — unchanged
    // -------------------------------------------------------------------------
    public static readonly BindableProperty MediaIdProperty =
        BindableProperty.Create(nameof(MediaId), typeof(int), typeof(MediaDetailHeader));

    public static readonly BindableProperty MediaProperty =
        BindableProperty.Create(nameof(Media), typeof(object), typeof(MediaDetailHeader));

    public static readonly BindableProperty TitleProperty =
        BindableProperty.Create(nameof(Title), typeof(string), typeof(MediaDetailHeader));

    public static readonly BindableProperty YearProperty =
        BindableProperty.Create(nameof(Year), typeof(string), typeof(MediaDetailHeader));

    public static readonly BindableProperty ImageProperty =
        BindableProperty.Create(nameof(Image), typeof(string), typeof(MediaDetailHeader), "noposter");

    public static readonly BindableProperty BackdropProperty =
        BindableProperty.Create(nameof(Backdrop), typeof(string), typeof(MediaDetailHeader), "noposter");

    public static readonly BindableProperty ShareMediaProperty =
        BindableProperty.Create(nameof(ShareMedia), typeof(ICommand), typeof(MediaDetailHeader));

    public static readonly BindableProperty AddToWatchlistProperty =
        BindableProperty.Create(nameof(AddToWatchlist), typeof(ICommand), typeof(MediaDetailHeader));

    public static readonly BindableProperty AddToHistoryProperty =
        BindableProperty.Create(nameof(AddToHistory), typeof(ICommand), typeof(MediaDetailHeader));

    public static readonly BindableProperty GotoImdbProperty =
        BindableProperty.Create(nameof(GotoImdb), typeof(ICommand), typeof(MediaDetailHeader));

    public static readonly BindableProperty GotoTmdbProperty =
        BindableProperty.Create(nameof(GotoTmdb), typeof(ICommand), typeof(MediaDetailHeader));

    // -------------------------------------------------------------------------
    // String properties — each paired with a computed bool property.
    // FIX: propertyChanged callback sets the bool once when the value changes,
    //      eliminating StringNullOrEmptyBoolConverter running on every layout pass.
    // -------------------------------------------------------------------------
    public static readonly BindableProperty GenreTextProperty =
        BindableProperty.Create(nameof(GenreText), typeof(string), typeof(MediaDetailHeader),
            propertyChanged: (b, _, n) => ((MediaDetailHeader)b).HasGenreText = !string.IsNullOrEmpty((string)n));

    public static readonly BindableProperty HasGenreTextProperty =
        BindableProperty.Create(nameof(HasGenreText), typeof(bool), typeof(MediaDetailHeader), false);

    public static readonly BindableProperty DurationProperty =
        BindableProperty.Create(nameof(Duration), typeof(string), typeof(MediaDetailHeader),
            propertyChanged: (b, _, n) => ((MediaDetailHeader)b).HasDuration = !string.IsNullOrEmpty((string)n));

    public static readonly BindableProperty HasDurationProperty =
        BindableProperty.Create(nameof(HasDuration), typeof(bool), typeof(MediaDetailHeader), false);

    public static readonly BindableProperty ReleaseDateProperty =
        BindableProperty.Create(nameof(ReleaseDate), typeof(string), typeof(MediaDetailHeader),
            propertyChanged: (b, _, n) => ((MediaDetailHeader)b).HasReleaseDate = !string.IsNullOrEmpty((string)n));

    public static readonly BindableProperty HasReleaseDateProperty =
        BindableProperty.Create(nameof(HasReleaseDate), typeof(bool), typeof(MediaDetailHeader), false);

    public static readonly BindableProperty EpisodeNumberProperty =
        BindableProperty.Create(nameof(EpisodeNumber), typeof(string), typeof(MediaDetailHeader),
            propertyChanged: (b, _, n) => ((MediaDetailHeader)b).HasEpisodeNumber = !string.IsNullOrEmpty((string)n));

    public static readonly BindableProperty HasEpisodeNumberProperty =
        BindableProperty.Create(nameof(HasEpisodeNumber), typeof(bool), typeof(MediaDetailHeader), false);

    public static readonly BindableProperty OverviewProperty =
        BindableProperty.Create(nameof(Overview), typeof(string), typeof(MediaDetailHeader),
            propertyChanged: (b, _, n) => ((MediaDetailHeader)b).HasOverview = !string.IsNullOrEmpty((string)n));

    public static readonly BindableProperty HasOverviewProperty =
        BindableProperty.Create(nameof(HasOverview), typeof(bool), typeof(MediaDetailHeader), false);

    public static readonly BindableProperty TaglineProperty =
        BindableProperty.Create(nameof(Tagline), typeof(string), typeof(MediaDetailHeader),
            propertyChanged: (b, _, n) => ((MediaDetailHeader)b).HasTagline = !string.IsNullOrEmpty((string)n));

    public static readonly BindableProperty HasTaglineProperty =
        BindableProperty.Create(nameof(HasTagline), typeof(bool), typeof(MediaDetailHeader), false);

    public static readonly BindableProperty TmdbRatingProperty =
        BindableProperty.Create(nameof(TmdbRating), typeof(string), typeof(MediaDetailHeader),
            propertyChanged: (b, _, n) => ((MediaDetailHeader)b).HasTmdbRating = !string.IsNullOrEmpty((string)n));

    public static readonly BindableProperty HasTmdbRatingProperty =
        BindableProperty.Create(nameof(HasTmdbRating), typeof(bool), typeof(MediaDetailHeader), false);

    public static readonly BindableProperty ImdbRatingProperty =
        BindableProperty.Create(nameof(ImdbRating), typeof(string), typeof(MediaDetailHeader),
            propertyChanged: (b, _, n) => ((MediaDetailHeader)b).HasImdbRating = !string.IsNullOrEmpty((string)n));

    public static readonly BindableProperty HasImdbRatingProperty =
        BindableProperty.Create(nameof(HasImdbRating), typeof(bool), typeof(MediaDetailHeader), false);

    public static readonly BindableProperty ImdbIdProperty =
        BindableProperty.Create(nameof(ImdbId), typeof(string), typeof(MediaDetailHeader),
            propertyChanged: (b, _, n) => ((MediaDetailHeader)b).HasImdbId = !string.IsNullOrEmpty((string)n));

    public static readonly BindableProperty HasImdbIdProperty =
        BindableProperty.Create(nameof(HasImdbId), typeof(bool), typeof(MediaDetailHeader), false);

    public static readonly BindableProperty WatchlistIconSourceProperty =
        BindableProperty.Create(nameof(WatchlistIconSource), typeof(string), typeof(MediaDetailHeader),
            propertyChanged: (b, _, n) => ((MediaDetailHeader)b).HasWatchlistIcon = !string.IsNullOrEmpty((string)n));

    public static readonly BindableProperty HasWatchlistIconProperty =
        BindableProperty.Create(nameof(HasWatchlistIcon), typeof(bool), typeof(MediaDetailHeader), false);

    public static readonly BindableProperty HistoryIconSourceProperty =
        BindableProperty.Create(nameof(HistoryIconSource), typeof(string), typeof(MediaDetailHeader),
            propertyChanged: (b, _, n) => ((MediaDetailHeader)b).HasHistoryIcon = !string.IsNullOrEmpty((string)n));

    public static readonly BindableProperty HasHistoryIconProperty =
        BindableProperty.Create(nameof(HasHistoryIcon), typeof(bool), typeof(MediaDetailHeader), false);

    // -------------------------------------------------------------------------
    // Watch providers — collection + bool visibility + tap command
    // -------------------------------------------------------------------------

    /// <summary>
    /// The list of streaming providers to display. Bind to the ViewModel's
    /// WatchProviders collection. When this changes, HasWatchProviders updates
    /// automatically via the propertyChanged callback.
    /// </summary>
    public static readonly BindableProperty WatchProvidersProperty =
        BindableProperty.Create(nameof(WatchProviders), typeof(IEnumerable<WatchProvider1>), typeof(MediaDetailHeader),
            propertyChanged: (b, oldVal, newVal) =>
            {
                var header = (MediaDetailHeader)b;
                if (oldVal is System.Collections.Specialized.INotifyCollectionChanged oldCollection)
                    oldCollection.CollectionChanged -= header.OnWatchProvidersCollectionChanged;
                if (newVal is System.Collections.Specialized.INotifyCollectionChanged newCollection)
                    newCollection.CollectionChanged += header.OnWatchProvidersCollectionChanged;
                header.HasWatchProviders = (newVal as IEnumerable<WatchProvider1>)?.Any() == true;
            });

    public static readonly BindableProperty HasWatchProvidersProperty =
        BindableProperty.Create(nameof(HasWatchProviders), typeof(bool), typeof(MediaDetailHeader), false);

    /// <summary>
    /// Command invoked when the user taps a provider logo.
    /// Bind to ViewModel's OpenProviderCommand.
    /// CommandParameter is the tapped WatchProvider instance.
    /// </summary>
    public static readonly BindableProperty OpenProviderProperty =
        BindableProperty.Create(nameof(OpenProvider), typeof(ICommand), typeof(MediaDetailHeader));

    // -------------------------------------------------------------------------
    // Property accessors
    // -------------------------------------------------------------------------
    public object Media { get => GetValue(MediaProperty); set => SetValue(MediaProperty, value); }
    public int MediaId { get => (int)GetValue(MediaIdProperty); set => SetValue(MediaIdProperty, value); }
    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string Year { get => (string)GetValue(YearProperty); set => SetValue(YearProperty, value); }
    public string Image { get => (string)GetValue(ImageProperty); set => SetValue(ImageProperty, value); }
    public string Backdrop { get => (string)GetValue(BackdropProperty); set => SetValue(BackdropProperty, value); }

    public string GenreText { get => (string)GetValue(GenreTextProperty); set => SetValue(GenreTextProperty, value); }
    public bool HasGenreText { get => (bool)GetValue(HasGenreTextProperty); set => SetValue(HasGenreTextProperty, value); }

    public string Duration { get => (string)GetValue(DurationProperty); set => SetValue(DurationProperty, value); }
    public bool HasDuration { get => (bool)GetValue(HasDurationProperty); set => SetValue(HasDurationProperty, value); }

    public string ReleaseDate { get => (string)GetValue(ReleaseDateProperty); set => SetValue(ReleaseDateProperty, value); }
    public bool HasReleaseDate { get => (bool)GetValue(HasReleaseDateProperty); set => SetValue(HasReleaseDateProperty, value); }

    public string EpisodeNumber { get => (string)GetValue(EpisodeNumberProperty); set => SetValue(EpisodeNumberProperty, value); }
    public bool HasEpisodeNumber { get => (bool)GetValue(HasEpisodeNumberProperty); set => SetValue(HasEpisodeNumberProperty, value); }

    public string Overview { get => (string)GetValue(OverviewProperty); set => SetValue(OverviewProperty, value); }
    public bool HasOverview { get => (bool)GetValue(HasOverviewProperty); set => SetValue(HasOverviewProperty, value); }

    public string Tagline { get => (string)GetValue(TaglineProperty); set => SetValue(TaglineProperty, value); }
    public bool HasTagline { get => (bool)GetValue(HasTaglineProperty); set => SetValue(HasTaglineProperty, value); }

    public string TmdbRating
    {
        get
        {
            var data = GetValue(TmdbRatingProperty);
            if (data == null) return string.Empty;
            var strData = data.ToString();
            if (double.TryParse(strData, out var rating))
                return rating.ToString("0.0");
            return strData;
        }
        set => SetValue(TmdbRatingProperty, value);
    }
    public bool HasTmdbRating { get => (bool)GetValue(HasTmdbRatingProperty); set => SetValue(HasTmdbRatingProperty, value); }

    public string ImdbRating { get => (string)GetValue(ImdbRatingProperty); set => SetValue(ImdbRatingProperty, value); }
    public bool HasImdbRating { get => (bool)GetValue(HasImdbRatingProperty); set => SetValue(HasImdbRatingProperty, value); }
    //public double ImdbRatingOpacity => string.IsNullOrWhiteSpace(ImdbRating) ? 0.0 : 1.0;
    public string ImdbId { get => (string)GetValue(ImdbIdProperty); set => SetValue(ImdbIdProperty, value); }
    public bool HasImdbId { get => (bool)GetValue(HasImdbIdProperty); set => SetValue(HasImdbIdProperty, value); }

    public string WatchlistIconSource { get => (string)GetValue(WatchlistIconSourceProperty); set => SetValue(WatchlistIconSourceProperty, value); }
    public bool HasWatchlistIcon { get => (bool)GetValue(HasWatchlistIconProperty); set => SetValue(HasWatchlistIconProperty, value); }

    public string HistoryIconSource { get => (string)GetValue(HistoryIconSourceProperty); set => SetValue(HistoryIconSourceProperty, value); }
    public bool HasHistoryIcon { get => (bool)GetValue(HasHistoryIconProperty); set => SetValue(HasHistoryIconProperty, value); }

    public IEnumerable<WatchProvider1> WatchProviders { get => (IEnumerable<WatchProvider1>)GetValue(WatchProvidersProperty); set => SetValue(WatchProvidersProperty, value); }
    public bool HasWatchProviders { get => (bool)GetValue(HasWatchProvidersProperty); set => SetValue(HasWatchProvidersProperty, value); }
    public ICommand OpenProvider { get => (ICommand)GetValue(OpenProviderProperty); set => SetValue(OpenProviderProperty, value); }

    public ICommand AddToWatchlist { get => (ICommand)GetValue(AddToWatchlistProperty); set => SetValue(AddToWatchlistProperty, value); }
    public ICommand AddToHistory { get => (ICommand)GetValue(AddToHistoryProperty); set => SetValue(AddToHistoryProperty, value); }
    public ICommand GotoImdb { get => (ICommand)GetValue(GotoImdbProperty); set => SetValue(GotoImdbProperty, value); }
    public ICommand GotoTmdb { get => (ICommand)GetValue(GotoTmdbProperty); set => SetValue(GotoTmdbProperty, value); }
    public ICommand ShareMedia { get => (ICommand)GetValue(ShareMediaProperty); set => SetValue(ShareMediaProperty, value); }

    // -------------------------------------------------------------------------
    // Constructor
    // -------------------------------------------------------------------------
    public MediaDetailHeader()
    {
        InitializeComponent();
    }

    // -------------------------------------------------------------------------
    // Collection change handler
    // -------------------------------------------------------------------------
    private void OnWatchProvidersCollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        HasWatchProviders = (WatchProviders as IEnumerable<WatchProvider1>)?.Any() == true;
    }

    // -------------------------------------------------------------------------
    // Event handlers — unchanged
    // -------------------------------------------------------------------------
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
                    type = $"tv/{season.Id}/season/{season.SeasonNumber}";
                break;
        }

        if (string.IsNullOrWhiteSpace(type)) return;

        Share.RequestAsync(new ShareTextRequest
        {
            Uri = $"https://www.themoviedb.org/{type}",
            Title = "Share Media"
        }).FireAndForget();
    }

    private void BtnHome_OnClicked(object? sender, EventArgs e)
    {
        Shell.Current.Navigation.PopToRootAsync(true).FireAndForget();
        (Application.Current.MainPage as AppShell).SwitchtoTab(0);
    }

    private void OnProviderSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection?.FirstOrDefault() is WatchProvider1 provider)
        {
            OpenProvider?.Execute(provider);
            // Deselect immediately so the same item can be tapped again
            ((CollectionView)sender).SelectedItem = null;
        }
    }
}