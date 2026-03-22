using System.Collections.ObjectModel;
using System.Windows.Input;
using AsyncAwaitBestPractices;
using CommunityToolkit.Mvvm.ComponentModel;
using Movieverse.Caching;
using Movieverse.Models;
using Movieverse.Pages;

namespace Movieverse.PageModels;

public class IntroScreenViewModel : ObservableObject
{
    private readonly ILocalCache _localCache;

    public IntroScreenViewModel(ILocalCache localCache)// : base(tmdbService)
    {
        _localCache = localCache;
    }

    public async Task Appearing()
    {
        if (await _localCache.GetAsync("welcomePageSeen") == "true")
        {
            await Shell.Current.GoToAsync(nameof(MainPage), true);
            return;
        }

        //Task.Factory.StartNew(async () =>
        //{
        //    await __tmdbService.GetNowPlayingMoviesAsync();
        //    await __tmdbService.GetUpcomingMoviesAsync();
        //    await __tmdbService.GetPopularMoviesAsync();
        //    await __tmdbService.GetTopRatedMoviesAsync();
        //    await __tmdbService.GetPopularPeopleAsync();
        //    await __tmdbService.GetTrendingAsync();
        //});
        IntroScreens.Add(new IntroScreenModel
        {
            IntroTitle = "Explore movies and TV shows",
            IntroDescription = "Explore trending, now playing, top rated movies and TV shows, and more",
            IntroImage = "media_explore"
        });

        IntroScreens.Add(new IntroScreenModel
        {
            IntroTitle = "Search any movie, TV show or celebrity",
            IntroDescription = "Search and learn about your favorite movie, TV show or celebrity",
            IntroImage = "media_search"
        });

        IntroScreens.Add(new IntroScreenModel
        {
            IntroTitle = "Save your data",
            IntroDescription = "Save your movie/TV shows watchlist, history or favorite celebrity list",
            IntroImage = "media_watchlist"
        });
    }


    public ICommand NextCommand => new Command(async () =>
    {
        if (Position >= IntroScreens.Count - 1)
        {
            await Shell.Current.GoToAsync(nameof(MainPage));
            await _localCache.SetAsync("welcomePageSeen", "true");
        }
        else
        {
            Position += 1;
        }
    });

    #region Properties

    private string _buttonText = "Next";

    public string ButtonText
    {
        get => _buttonText;
        set => SetProperty(ref _buttonText, value);
    }

    private int _position;

    public int Position
    {
        get => _position;
        set
        {
            SetProperty(ref _position, value);
            ButtonText = value == IntroScreens.Count - 1 ? "Start" : "Next";
        }
    }

    public ObservableCollection<IntroScreenModel> IntroScreens { get; set; } = new();

    #endregion
}