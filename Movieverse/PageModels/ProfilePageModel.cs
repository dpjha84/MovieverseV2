using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Mopups.Services;
using Plugin.Firebase.Auth;
using System.Collections.ObjectModel;
using Country = Movieverse.Pages.Country;
using Language = Movieverse.Pages.Language;
//using TraktNet;

namespace Movieverse.PageModels;

//[QueryProperty("User", "User")]
public partial class ProfilePageModel : ObservableObject
{
    //[ObservableProperty] private IFirebaseUser _user;
    private readonly IGoogleAuthService _googleService;
    [ObservableProperty] private string _userName = "My Profile";
    [ObservableProperty] private string _userImageUrl = "user.jpg";

    public ProfilePageModel(IGoogleAuthService googleService)
    {
        _googleService = googleService;
    }

    [RelayCommand]
    private void Refresh()
    {
        UserName = _googleService.UserName ?? "Unknown";
        UserImageUrl = _googleService.PhotoUrl;
    }

    [RelayCommand]
    private async Task SignOut()
    {
        try
        {


            await _googleService.LogOutAsync();
            Globals.LastLoginTime = DateTime.Now;
            await Shell.Current.GoToAsync(nameof(SettingsPage), true);
        }
        catch (Exception ex)
        {
            await App.Current.MainPage.DisplayAlert("Error", ex.Message, "OK");
        }
    }

    [RelayCommand]
    private async Task Back()
    {
        await Shell.Current.GoToAsync("..", true);
    }
}