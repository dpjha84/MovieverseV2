using Movieverse.Helpers;

namespace Movieverse.Pages;

public partial class FullScreenImagesPage : ContentPage
{
    private readonly FullScreenImagesPageModel vm;

    public FullScreenImagesPage(FullScreenImagesPageModel viewModel)
    {
        BindingContext = vm = viewModel;
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        vm.InitAsync1().FireAndForget();
    }
}