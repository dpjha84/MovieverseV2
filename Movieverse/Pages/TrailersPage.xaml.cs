using AsyncAwaitBestPractices;
using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;

namespace Movieverse.Pages;

public partial class TrailersPage
{
    private readonly TrailersPageModel _viewModel;

    public TrailersPage(TrailersPageModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    // protected override async void OnAppearing()
    // {
    //     try
    //     {
    //         base.OnAppearing();
    //         await _viewModel.InitAsync();
    //     }
    //     catch (Exception e)
    //     {
    //         Console.WriteLine(e);
    //     }
    // }
}