using Meetings.ViewModels;
using System.Diagnostics;

namespace Meetings.Views;

[QueryProperty(nameof(UserId), "userId")]
[QueryProperty(nameof(UserName), "userName")] // Добавляем параметр для имени
public partial class ChatPage : ContentPage
{
    private int userId;
    private string userName; // Добавляем поле для имени
    private readonly ChatViewModel _viewModel;

    public int UserId
    {
        get => userId;
        set
        {
            userId = value;
            if (_viewModel != null)
            {
                _viewModel.LoadChatAsync(userId);
            }
        }
    }

    // Добавляем свойство для имени пользователя
    public string UserName
    {
        get => userName;
        set
        {
            userName = value;
            // Если имя передано, устанавливаем его в заголовок
            if (!string.IsNullOrEmpty(userName) && _viewModel != null)
            {
                _viewModel.OtherUserName = userName;
            }
        }
    }

    public ChatPage(ChatViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
        _viewModel = vm;
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }

    private async void OnProfileClicked(object sender, EventArgs e)
    {
        if (_viewModel != null && userId > 0)
        {
            // Переходим в профиль собеседника
            await Shell.Current.GoToAsync($"userprofile?userId={userId}");
        }
    }

    private void OnDeleteChatClicked(object sender, EventArgs e)
    {
        if (_viewModel?.DeleteChatCommand?.CanExecute(null) == true)
        {
            _viewModel.DeleteChatCommand.Execute(null);
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (_viewModel != null && userId > 0)
        {
            await _viewModel.LoadChatAsync(userId);
        }
    }
}