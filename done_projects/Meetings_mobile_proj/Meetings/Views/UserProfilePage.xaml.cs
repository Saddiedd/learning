using Meetings.ViewModels;
using Meetings.Services.Interfaces;
namespace Meetings.Views;

[QueryProperty(nameof(UserId), "userId")]
public partial class UserProfilePage : ContentPage
{
    private int userId;
    public int UserId
    {
        get => userId;
        set
        {
            userId = value;

            if (BindingContext is UserProfileViewModel vm)
            {
                // грузим профиль по userId
                vm.LoadProfileAsync(userId);
            }
        }
    }

    public UserProfilePage(UserProfileViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
