using DBapp.Models;
using DBapp.Services;
using System.Collections.ObjectModel;

namespace DBapp.Views
{
    public partial class PerformanceManagementPage : ContentPage
    {
        private readonly PerformanceManagementService _managementService;
        private readonly AuthService _authService;

        private ObservableCollection<Performance> _performances;
        private List<Performance> _allPerformances;

        public PerformanceManagementPage(PerformanceManagementService managementService, AuthService authService)
        {
            InitializeComponent();
            _managementService = managementService;
            _authService = authService;

            _performances = new ObservableCollection<Performance>();
            PerformancesCollectionView.ItemsSource = _performances;

            SetupEventHandlers();
            LoadGenres();
            LoadPerformancesAsync();
        }

        private void SetupEventHandlers()
        {
            AddButton.Clicked += OnAddClicked;
            SearchEntry.TextChanged += OnSearchTextChanged;
            GenrePicker.SelectedIndexChanged += OnFilterChanged;
            ActiveCheckBox.CheckedChanged += OnFilterChanged;
            RefreshView.Refreshing += OnRefreshing;
        }

        private void LoadGenres()
        {
            GenrePicker.SelectedIndex = 0; // "Все жанры"
        }

        private async void LoadPerformancesAsync()
        {
            if (!_authService.IsManager)
            {
                await DisplayAlert("Ошибка", "Недостаточно прав для управления представлениями", "OK");
                await Shell.Current.GoToAsync("..");
                return;
            }

            try
            {
                RefreshView.IsRefreshing = true;

                var searchTerm = SearchEntry.Text;
                var genreFilter = GenrePicker.SelectedIndex == 0 ? null : GenrePicker.SelectedItem?.ToString();
                var activeOnly = ActiveCheckBox.IsChecked;

                _allPerformances = await _managementService.GetPerformancesAsync(searchTerm, genreFilter, activeOnly);

                _performances.Clear();
                foreach (var performance in _allPerformances)
                {
                    _performances.Add(performance);
                }

                NoDataLabel.IsVisible = !_performances.Any();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка", $"Не удалось загрузить представления: {ex.Message}", "OK");
            }
            finally
            {
                RefreshView.IsRefreshing = false;
            }
        }

        private async void OnAddClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("//AddPerformancePage");
        }

        private async void OnEditClicked(object sender, EventArgs e)
        {
            var button = (Button)sender;
            var performance = (Performance)button.BindingContext;

            if (performance != null)
            {
                // Переход на страницу редактирования с передачей параметров
                var parameters = new Dictionary<string, object>
                {
                    { "Performance", performance }
                };
                await Shell.Current.GoToAsync("//EditPerformancePage", parameters);
            }
        }

        private async void OnStatsClicked(object sender, EventArgs e)
        {
            var button = (Button)sender;
            var performance = (Performance)button.BindingContext;

            if (performance != null)
            {
                try
                {
                    var stats = await _managementService.GetPerformanceStatsAsync(performance.ID);

                    if (stats != null)
                    {
                        await DisplayAlert(
                            $"Статистика: {performance.Title}",
                            $"🎫 Всего мест: {stats.TotalSeats}\n" +
                            $"✅ Забронировано: {stats.BookedSeats}\n" +
                            $"🆓 Свободно: {stats.AvailableSeats}\n" +
                            $"💰 Выручка: {stats.TotalRevenue} руб.\n" +
                            $"📊 Заполняемость: {stats.OccupancyRate:F1}%",
                            "OK");
                    }
                    else
                    {
                        await DisplayAlert("Ошибка", "Не удалось загрузить статистику", "OK");
                    }
                }
                catch (Exception ex)
                {
                    await DisplayAlert("Ошибка", $"Не удалось загрузить статистику: {ex.Message}", "OK");
                }
            }
        }

        private async void OnDeleteClicked(object sender, EventArgs e)
        {
            var button = (Button)sender;
            var performance = (Performance)button.BindingContext;

            if (performance != null)
            {
                bool confirm = await DisplayAlert(
                    "Удаление представления",
                    $"Вы уверены, что хотите удалить '{performance.Title}'?\n\nЭто действие нельзя отменить.",
                    "Да, удалить",
                    "Отмена");

                if (confirm)
                {
                    try
                    {
                        var (success, message) = await _managementService.DeletePerformanceAsync(performance.ID);
                        await DisplayAlert(success ? "Успех" : "Ошибка", message, "OK");

                        if (success)
                        {
                            LoadPerformancesAsync();
                        }
                    }
                    catch (Exception ex)
                    {
                        await DisplayAlert("Ошибка", $"Не удалось удалить представление: {ex.Message}", "OK");
                    }
                }
            }
        }

        private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            LoadPerformancesAsync();
        }

        private void OnFilterChanged(object sender, EventArgs e)
        {
            LoadPerformancesAsync();
        }

        private void OnRefreshing(object sender, EventArgs e)
        {
            LoadPerformancesAsync();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            LoadPerformancesAsync();
        }
    }
}