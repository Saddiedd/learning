using Meetings.ViewModels;
using System.Diagnostics;
namespace Meetings.Views;

public partial class ProfileViewPage : ContentPage
{
    public ProfileViewPage(ProfileViewViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
        Debug.WriteLine("📄 ProfileViewPage: Создана");
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        Debug.WriteLine("📄 ProfileViewPage: OnAppearing вызван");

        try
        {
            if (BindingContext is ProfileViewViewModel viewModel)
            {
                Debug.WriteLine("📄 ProfileViewPage: BindingContext найден");
                await viewModel.LoadProfileAsync();
            }
            else
            {
                Debug.WriteLine("❌ ProfileViewPage: BindingContext не найден!");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"❌ ProfileViewPage OnAppearing ошибка: {ex.Message}");
        }
    }
}
