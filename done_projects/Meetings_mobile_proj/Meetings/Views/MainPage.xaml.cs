using Meetings.ViewModels;

namespace Meetings.Views;

public partial class MainPage : ContentPage
{
    public MainPage(MainPageViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        System.Diagnostics.Debug.WriteLine("📄 MainPage: создана");
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        System.Diagnostics.Debug.WriteLine("📄 MainPage: OnAppearing");

        try
        {
            if (BindingContext is MainPageViewModel viewModel)
            {
                await viewModel.LoadRecommendationsAsync();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"❌ Ошибка: {ex.Message}");
        }
    }
}
