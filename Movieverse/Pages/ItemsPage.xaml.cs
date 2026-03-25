namespace Movieverse.Pages;

public partial class ItemsPage
{
    public ItemsPage(ItemsPageModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        //UpdateView();

        //      CvMovies.RemainingItemsThreshold = 1;
        //      CvMovies.RemainingItemsThresholdReachedCommand = viewModel.LoadMoreCommand;

        //CvMovies.ItemsSource = viewModel.GetSource(viewModel.PageData);
        //CvMovies.RemainingItemsThresholdReachedCommandParameter = viewModel.PageData;
    }
    //protected override bool OnBackButtonPressed()
    //{
    //    if (BindingContext is PageModels.ItemsPageModel vm)
    //    {
    //        // Execute the command defined in BasePageModel
    //        vm.BackCommand.Execute(null);
    //        return true; // Tells Android we handled it
    //    }
    //    return base.OnBackButtonPressed();
    //}

    //protected override CollectionView Movies => CvMovies;
    //protected override string PageTitle => "Netflix originals";
}