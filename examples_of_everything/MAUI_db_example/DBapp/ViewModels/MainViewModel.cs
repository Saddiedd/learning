
using DBapp.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Windows.Input;

namespace DBapp.ViewModels
{
    public class MainViewModel : BaseViewModel
    {
        public ICommand NavigateToPerformancesCommand { get; }
        public ICommand NavigateToBookingsCommand { get; }
        public ICommand ShowAboutCommand { get; }

        private string _userInfo = "Тестирование...";
        public string UserInfo
        {
            get => _userInfo;
            set => SetProperty(ref _userInfo, value);
        }

        public MainViewModel()
        {
            Console.WriteLine("=== MainViewModel CONSTRUCTOR called ===");
            Title = "Театральная касса";

            // ПРОСТЫЕ команды - только уведомления для теста
            NavigateToPerformancesCommand = new Command(async () =>
            {
                Console.WriteLine("=== Navigate to Performances ===");
                try
                {
                    await Application.Current.MainPage.DisplayAlert("Навигация",
                        "Переход к спектаклям...", "OK");

                    // ПРОБУЕМ РАЗНЫЕ СПОСОБЫ НАВИГАЦИИ
                    await TryNavigateToPerformances();
                }
                catch (Exception ex)
                {
                    await Application.Current.MainPage.DisplayAlert("Ошибка",
                        $"Не удалось перейти: {ex.Message}", "OK");
                }
            });

            NavigateToBookingsCommand = new Command(async () =>
            {
                Console.WriteLine("=== Navigate to Bookings ===");
                try
                {
                    await Application.Current.MainPage.DisplayAlert("Навигация",
                        "Переход к бронированиям...", "OK");

                    // ПРОБУЕМ РАЗНЫЕ СПОСОБЫ НАВИГАЦИИ
                    await TryNavigateToBookings();
                }
                catch (Exception ex)
                {
                    await Application.Current.MainPage.DisplayAlert("Ошибка",
                        $"Не удалось перейти: {ex.Message}", "OK");
                }
            });

            ShowAboutCommand = new Command(async () =>
            {
                Console.WriteLine("=== About command ===");
                await Application.Current.MainPage.DisplayAlert("О театре",
                    "Добро пожаловать в наш театр!\n\nЛучшие спектакли города ждут вас!", "OK");
            });

            UpdateUserInfo();
        }

        private async Task TryNavigateToPerformances()
        {
            try
            {
                // СПОСОБ 1: Переключение таба по индексу
                if (Shell.Current?.CurrentItem is TabBar tabBar)
                {
                    if (tabBar.Items.Count > 1)
                    {
                        Shell.Current.CurrentItem = tabBar.Items[1];
                        await Application.Current.MainPage.DisplayAlert("УСПЕХ",
                            "Переключено на таб Спектакли!", "OK");
                        return;
                    }
                }

                // СПОСОБ 2: Поиск таба по Route
                var performancesTab = FindTabByRoute("PerformancesPage");
                if (performancesTab != null)
                {
                    Shell.Current.CurrentItem = performancesTab;
                    await Application.Current.MainPage.DisplayAlert("УСПЕХ",
                        "Найден таб по Route!", "OK");
                    return;
                }

                // СПОСОБ 3: GoToAsync
                await Shell.Current.GoToAsync("//PerformancesPage");
                await Application.Current.MainPage.DisplayAlert("УСПЕХ",
                    "GoToAsync выполнен!", "OK");

            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка навигации",
                    $"Все способы не сработали: {ex.Message}", "OK");
            }
        }

        private async Task TryNavigateToBookings()
        {
            try
            {
                // СПОСОБ 1: Переключение таба по индексу
                if (Shell.Current?.CurrentItem is TabBar tabBar)
                {
                    if (tabBar.Items.Count > 2)
                    {
                        Shell.Current.CurrentItem = tabBar.Items[2];
                        await Application.Current.MainPage.DisplayAlert("УСПЕХ",
                            "Переключено на таб Бронирования!", "OK");
                        return;
                    }
                }

                // СПОСОБ 2: Поиск таба по Route
                var bookingsTab = FindTabByRoute("BookingsPage");
                if (bookingsTab != null)
                {
                    Shell.Current.CurrentItem = bookingsTab;
                    await Application.Current.MainPage.DisplayAlert("УСПЕХ",
                        "Найден таб по Route!", "OK");
                    return;
                }

                // СПОСОБ 3: GoToAsync
                await Shell.Current.GoToAsync("//BookingsPage");
                await Application.Current.MainPage.DisplayAlert("УСПЕХ",
                    "GoToAsync выполнен!", "OK");

            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка навигации",
                    $"Все способы не сработали: {ex.Message}", "OK");
            }
        }

        private ShellItem FindTabByRoute(string route)
        {
            try
            {
                if (Shell.Current?.CurrentItem is TabBar tabBar)
                {
                    foreach (var tab in tabBar.Items)
                    {
                        // Проверяем разные варианты Route
                        if (tab.Route == route ||
                            (tab.Items.Count > 0 && tab.Items[0].Route == route) ||
                            tab.Title?.Contains(route) == true)
                        {
                            return tab;
                        }
                    }
                }
                return null;
            }
            catch
            {
                return null;
            }
        }

        private void UpdateUserInfo()
        {
            try
            {
                var authService = App.Current?.Handler?.MauiContext?.Services.GetService<AuthService>();
                UserInfo = authService?.GetUserInfo() ?? "Не авторизован";
            }
            catch
            {
                UserInfo = "Ошибка загрузки";
            }
        }

        public MainViewModel(AuthService authService) : this()
        {
            if (authService != null)
            {
                UserInfo = authService.GetUserInfo() ?? "Авторизован";
            }
        }
    }
}
