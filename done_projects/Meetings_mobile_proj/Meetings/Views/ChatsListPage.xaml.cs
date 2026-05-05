using Meetings.ViewModels;

namespace Meetings.Views;

public partial class ChatsListPage : ContentPage
{
    private readonly ChatsListViewModel _viewModel;

    public ChatsListPage(ChatsListViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // Вызываем метод загрузки напрямую
        await _viewModel.LoadConversationsAsync();
    }
}