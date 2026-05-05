
using DBapp.Services;
using DBapp.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace DBapp.Views
{
    public partial class MainPage : ContentPage
    {
        public MainPage()
        {
            InitializeComponent();

            // УСТАНАВЛИВАЕМ BindingContext ВРУЧНУЮ
            SetBindingContext();
        }

        private void SetBindingContext()
        {
            try
            {
                Console.WriteLine("=== Setting BindingContext ===");

                // Способ 1: Через DI
                var viewModel = App.Current?.Handler?.MauiContext?.Services.GetService<MainViewModel>();

                if (viewModel != null)
                {
                    this.BindingContext = viewModel;
                    Console.WriteLine("=== BindingContext set via DI ===");
                }
                else
                {
                    // Способ 2: Создаем вручную
                    var databaseService = new DatabaseService();
                    var authService = new AuthService(databaseService);
                    this.BindingContext = new MainViewModel(authService);
                    Console.WriteLine("=== BindingContext set manually ===");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"=== Error setting BindingContext: {ex.Message} ===");

                // Fallback: создаем простую ViewModel
                this.BindingContext = new MainViewModel();
            }
        }

        private async void OnTestBindingContextClicked(object sender, EventArgs e)
        {
            try
            {
                var vm = this.BindingContext as MainViewModel;
                if (vm == null)
                {
                    await DisplayAlert("Ошибка", "BindingContext is NULL", "OK");
                    return;
                }

                await DisplayAlert("Успех",
                    $"BindingContext установлен!\nUserInfo: {vm.UserInfo}", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }

        private async void OnTestShellStateClicked(object sender, EventArgs e)
        {
            try
            {
                var shell = Shell.Current;
                var currentItem = shell?.CurrentItem;
                var tabBar = currentItem as TabBar;

                string info = $"Shell: {shell != null}\n" +
                             $"CurrentItem: {currentItem?.GetType().Name}\n" +
                             $"Is TabBar: {tabBar != null}\n" +
                             $"Tab count: {tabBar?.Items?.Count ?? 0}\n" +
                             $"Current tab: {shell?.CurrentPage?.Title}";

                await DisplayAlert("Состояние Shell", info, "OK");

                // Дополнительная диагностика
                if (tabBar != null)
                {
                    for (int i = 0; i < tabBar.Items.Count; i++)
                    {
                        Console.WriteLine($"Tab {i}: {tabBar.Items[i].Title} - {tabBar.Items[i].Route}");
                    }
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }

        private async void OnTestPerformancesClicked(object sender, EventArgs e)
        {
            try
            {
                // Пробуем разные способы навигации
                await Shell.Current.GoToAsync("//PerformancesPage");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка навигации", ex.Message, "OK");
            }
        }

        private async void OnTestBookingsClicked(object sender, EventArgs e)
        {
            try
            {
                await Shell.Current.GoToAsync("//BookingsPage");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка навигации", ex.Message, "OK");
            }
        }
        private async void OnLogoutClicked(object sender, EventArgs e)
        {
            bool confirm = await DisplayAlert("Выход", "Вы уверены, что хотите выйти?", "Да", "Нет");
            if (confirm)
            {
                try
                {
                    var authService = App.Current?.Handler?.MauiContext?.Services.GetService<AuthService>();
                    authService?.Logout();
                    await Shell.Current.GoToAsync("//LoginPage");
                }
                catch (Exception ex)
                {
                    await DisplayAlert("Ошибка", $"Не удалось выйти: {ex.Message}", "OK");
                }
            }
        }

        private async void OnTestTabsInfo(object sender, EventArgs e)
        {
            try
            {
                var shell = Shell.Current;
                var currentItem = shell?.CurrentItem;
                var tabBar = currentItem as TabBar;

                string info = "=== ИНФОРМАЦИЯ О ТАБАХ ===\n\n";

                if (tabBar != null)
                {
                    info += $"Табов найдено: {tabBar.Items.Count}\n\n";

                    for (int i = 0; i < tabBar.Items.Count; i++)
                    {
                        var tab = tabBar.Items[i];
                        info += $"Таб {i}:\n";
                        info += $"  Title: {tab.Title}\n";
                        info += $"  Route: {tab.Route}\n";
                        info += $"  Current Route: {tab.CurrentItem?.Route}\n";

                        if (tab.Items.Count > 0)
                        {
                            info += $"  First Item Route: {tab.Items[0].Route}\n";
                        }
                        info += "\n";
                    }
                }
                else
                {
                    info += "TabBar не найден!\n";
                    info += $"CurrentItem type: {currentItem?.GetType().Name}";
                }

                await DisplayAlert("Информация о табах", info, "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка", ex.Message, "OK");
            }
        }

    }
}
