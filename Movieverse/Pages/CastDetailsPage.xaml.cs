using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;

namespace Movieverse.Pages;

public partial class CastDetailsPage
{
    private readonly CastDetailsViewModel _vm;
    public CastDetailsPage(CastDetailsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _vm = viewModel;
    }

    //protected override void OnAppearing()
    //{
    // base.OnAppearing();
    // BtnHeart.Source = StorageService.IsFavorite(_vm.Person.Id) ? (Application.Current.RequestedTheme == AppTheme.Light ?
    //  "heart_filled" : "heart_filled_dark") : "heart";
    //}

    //private void BtnHeart_OnClicked(object sender, EventArgs e)
    //{
    //    if (!StorageService.IsFavorite(_vm.Person.Id))
    //    {
    //        BtnHeart.Source = (Application.Current.RequestedTheme == AppTheme.Light ?
    //            "heart_filled" : "heart_filled_dark");
    //        StorageService.AddToFavorites(Transformer.Instance.ToWatchableVisualMedia(_vm.Person));
    //        ShowSnackBar($"'{_vm.Person.Name}' added to Favorites");
    //    }
    //    else
    //    {
    //        BtnHeart.Source = "heart";
    //        StorageService.RemoveFromFavorites(Transformer.Instance.ToWatchableVisualMedia(_vm.Person));
    //        ShowSnackBar($"'{_vm.Person.Name}' removed from Favorites");
    //    }
    //    Globals.WatchlistReloadRequired = true;
    //}

    //private void ShowSnackBar(string message)
    //{
    //    CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();

    //    var snackbarOptions = new SnackbarOptions
    //    {
    //        BackgroundColor = (Application.Current.RequestedTheme == AppTheme.Light ?
    //            GetResource("LightThemeShade") as Color : GetResource("DarkThemeShade") as Color),

    //        TextColor = (Application.Current.RequestedTheme == AppTheme.Light ?
    //            GetResource("LabelText") as Color : GetResource("LabelTextDark") as Color),

    //        ActionButtonTextColor = (Application.Current.RequestedTheme == AppTheme.Light ?
    //            GetResource("Primary") as Color : GetResource("PrimaryDark") as Color),
    //        CornerRadius = new CornerRadius(30),
    //    };

    //    //var snackBar = Snackbar.Make(message, actionButtonText: "See List", action: async () =>
    //    //{
    //    //    await Shell.Current.GoToAsync(nameof(WatchlistPage));
    //    //}, visualOptions: snackbarOptions);

    //    //snackBar.Show(cancellationTokenSource.Token);
    //}

    //protected object GetResource(string v)
    //{
    //    var hasValue = Application.Current.Resources.TryGetValue(v, out object primaryColor);
    //    return primaryColor;
    //}
}