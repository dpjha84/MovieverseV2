using AsyncAwaitBestPractices;

namespace Movieverse.Pages;

public partial class FullScreenImagesPage : ContentPage
{
    private readonly FullScreenImagesPageModel vm;

    public FullScreenImagesPage(FullScreenImagesPageModel viewModel)
    {
        BindingContext = vm = viewModel;
        InitializeComponent();
        //CarouselView.Position = 1;
        //CarouselView.Position = 0;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        //if(CarouselView != null)
        //	CarouselView.Position = vm.StartIndex;
        vm.InitAsync1().SafeFireAndForget();
        //if (viewModel.CastImages.Count == 0)
        //{
        //	viewModel.LoadDataCommand.Execute(null);
        //}
    }

    //private void CarouselView_OnPositionChanged(object sender, PositionChangedEventArgs e)
    //{
    //	if (CarouselView != null)
    //		CarouselView.Position = e.CurrentPosition;
    //}
}