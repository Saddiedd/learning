using Meetings.ViewModels;
using System.Diagnostics;

namespace Meetings.Views;

public partial class MatchesPage : ContentPage
{
    private readonly MatchesViewModel _viewModel;

    public MatchesPage(MatchesViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        _viewModel = viewModel;
        Debug.WriteLine("📄 MatchesPage: создана");
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        Debug.WriteLine("📄 MatchesPage: OnAppearing");

        try
        {
            await _viewModel.LoadMatchesAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"❌ Ошибка загрузки матчей: {ex.Message}");
        }
    }
}