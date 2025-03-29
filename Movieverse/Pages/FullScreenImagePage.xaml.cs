using AsyncAwaitBestPractices;

namespace Movieverse.Pages;

public partial class FullScreenImagePage
{
    private FullScreenImagesPageModel vm;

    public FullScreenImagePage(FullScreenImagesPageModel viewModel)
    {
        BindingContext = viewModel;
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        vm.InitAsync1().SafeFireAndForget();
    }
}