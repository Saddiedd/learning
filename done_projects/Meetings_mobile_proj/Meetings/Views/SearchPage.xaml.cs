using Meetings.ViewModels;

namespace Meetings.Views;

public partial class SearchPage : ContentPage
{
    public SearchPage(SearchViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        System.Diagnostics.Debug.WriteLine("🔍 SearchPage: создана");
    }
}
