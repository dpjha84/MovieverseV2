using Movieverse.Models;
using Movieverse.PageModels;
using Movieverse.PageModels;

namespace Movieverse.Pages
{
    public partial class MainPage : ContentPage
    {
        public MainPage(MoviesViewModel model)
        {
            InitializeComponent();
            BindingContext = model;
        }
    }
}