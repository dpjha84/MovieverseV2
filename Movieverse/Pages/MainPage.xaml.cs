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

        protected override bool OnBackButtonPressed()
        {
            Task<bool> answer = DisplayAlert("Exit Movieverse?", "Do you want to exit?", "Yes", "No");
            answer.ContinueWith(task =>
            {
                if (task.Result)
                {
                    Application.Current.Quit();
                }
            });
            return true;
        }
    }


}