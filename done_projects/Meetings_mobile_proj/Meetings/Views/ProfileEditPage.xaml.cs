using Meetings.ViewModels;

namespace Meetings.Views;

public partial class ProfileEditPage : ContentPage
{
    public ProfileEditPage(ProfileEditViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
        System.Diagnostics.Debug.WriteLine("📝 ProfileEditPage: создана");
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        System.Diagnostics.Debug.WriteLine("📝 ProfileEditPage: OnAppearing");

        try
        {
            if (BindingContext is ProfileEditViewModel viewModel)
            {
                await viewModel.ReloadProfileAsync();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"❌ Ошибка: {ex.Message}");
        }
    }
}
