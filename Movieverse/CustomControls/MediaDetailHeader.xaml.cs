using AsyncAwaitBestPractices;
using CommunityToolkit.Mvvm.Input;
using TMDbLib.Objects.Movies;
using TMDbLib.Objects.TvShows;

namespace Movieverse.CustomControls;

public partial class MediaDetailHeader : ContentView
{
    //public string ReleaseGenreText
    //{
    //	get => (string)GetValue(TitleProperty);
    //	set => SetValue(TitleProperty, value);
    //}

    //public string Duration
    //{
    //	get => (string)GetValue(TitleProperty);
    //	set => SetValue(TitleProperty, value);
    //}

    //public string GenreText
    //{
    //	get => (string)GetValue(TitleProperty);
    //	set => SetValue(TitleProperty, value);
    //}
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

	public static readonly BindableProperty YearProperty = BindableProperty.Create(nameof(Year),
		typeof(string),
		typeof(MediaDetailHeader));

	public static readonly BindableProperty DurationProperty = BindableProperty.Create(nameof(Duration),
		typeof(string),
		typeof(MediaDetailHeader));

	public static readonly BindableProperty ImageProperty = BindableProperty.Create(nameof(Image),
        typeof(string),
        typeof(MediaDetailHeader), "noposter");

    public static readonly BindableProperty BackdropProperty = BindableProperty.Create(nameof(Backdrop),
        typeof(string),
        typeof(MediaDetailHeader), "noposter");

	public static readonly BindableProperty ShareMediaProperty =
		BindableProperty.Create(nameof(ShareMedia), typeof(RelayCommand), typeof(MediaDetailHeader));

	public MediaDetailHeader()
    {
        //InitializeComponent();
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

	public string Year
	{
		get => (string)GetValue(YearProperty);
		set => SetValue(YearProperty, value);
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

    public RelayCommand ShareMedia
    {
	    get => (RelayCommand)GetValue(ShareMediaProperty);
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

		if(string.IsNullOrWhiteSpace(type)) return;

	    Share.RequestAsync(new ShareTextRequest
		{
			Uri = $"https://www.themoviedb.org/{type}",
			Title = $"Share Media"
		}).SafeFireAndForget();
	}
    private void BtnHome_OnClicked(object? sender, EventArgs e)
    {
		Shell.Current.Navigation.PopToRootAsync(true).SafeFireAndForget();
		((AppShell)App.Current.MainPage).SwitchtoTab(0);
	}
    private void BtnBack_OnClicked(object? sender, EventArgs e)
    {
	    Shell.Current.GoToAsync("..", true).SafeFireAndForget();
	    //((AppShell)App.Current.MainPage).SwitchtoTab(0);
    }
}