using System.Collections.ObjectModel;
using System.Windows.Input;
using DBapp.Models;
using DBapp.Services;

namespace DBapp.ViewModels
{
    public class PerformanceManagementViewModel : BaseViewModel
    {
        private readonly PerformanceManagementService _managementService;
        private readonly AuthService _authService;
        private List<Performance> _allPerformances;

        public ObservableCollection<Performance> Performances { get; } = new();
        public ObservableCollection<string> Genres { get; } = new();
        public ObservableCollection<ManagementAction> ManagementActions { get; } = new();

        // Команды
        public ICommand RefreshCommand { get; }
        public ICommand AddPerformanceCommand { get; }
        public ICommand EditPerformanceCommand { get; }
        public ICommand DeletePerformanceCommand { get; }
        public ICommand ToggleActiveCommand { get; }
        public ICommand ShowStatsCommand { get; }

        // Свойства для фильтрации
        private string _searchTerm;
        public string SearchTerm
        {
            get => _searchTerm;
            set
            {
                SetProperty(ref _searchTerm, value);
                ApplyFilter();
            }
        }

        private string _selectedGenre = "Все жанры";
        public string SelectedGenre
        {
            get => _selectedGenre;
            set
            {
                SetProperty(ref _selectedGenre, value);
                ApplyFilter();
            }
        }

        private bool _showActiveOnly = true;
        public bool ShowActiveOnly
        {
            get => _showActiveOnly;
            set
            {
                SetProperty(ref _showActiveOnly, value);
                ApplyFilter();
            }
        }

        public PerformanceManagementViewModel(PerformanceManagementService managementService, AuthService authService)
        {
            _managementService = managementService;
            _authService = authService;

            Title = "Управление представлениями";

            // Инициализация команд
            RefreshCommand = new Command(async () => await LoadPerformancesAsync());
            AddPerformanceCommand = new Command(async () => await ShowAddPerformanceForm());
            EditPerformanceCommand = new Command<Performance>(async (p) => await ShowEditPerformanceForm(p));
            DeletePerformanceCommand = new Command<Performance>(async (p) => await DeletePerformanceAsync(p));
            ToggleActiveCommand = new Command<Performance>(async (p) => await TogglePerformanceActiveAsync(p));
            ShowStatsCommand = new Command<Performance>(async (p) => await ShowPerformanceStatsAsync(p));

            // Загрузка данных
            LoadGenres();
            LoadManagementActions();
            LoadPerformancesAsync().SafeFireAndForget();
        }

        private async Task LoadPerformancesAsync()
        {
            if (IsBusy) return;

            IsBusy = true;

            try
            {
                Performances.Clear();
                var performances = await _managementService.GetPerformancesAsync(SearchTerm, SelectedGenre, ShowActiveOnly);

                foreach (var performance in performances)
                {
                    Performances.Add(performance);
                }
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    $"Не удалось загрузить представления: {ex.Message}", "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void LoadGenres()
        {
            Genres.Clear();
            Genres.Add("Все жанры");
            Genres.Add("Драма");
            Genres.Add("Комедия");
            Genres.Add("Трагедия");
            Genres.Add("Балет");
            Genres.Add("Опера");
            Genres.Add("Мюзикл");
        }

        private void LoadManagementActions()
        {
            ManagementActions.Clear();

            ManagementActions.Add(new ManagementAction
            {
                Text = "✏️ Редактировать",
                Command = EditPerformanceCommand,
                Color = Color.FromArgb("#3498db")
            });

            ManagementActions.Add(new ManagementAction
            {
                Text = "📊 Статистика",
                Command = ShowStatsCommand,
                Color = Color.FromArgb("#9b59b6")
            });

            ManagementActions.Add(new ManagementAction
            {
                Text = "🗑️ Удалить",
                Command = DeletePerformanceCommand,
                Color = Color.FromArgb("#e74c3c")
            });
        }

        private void ApplyFilter()
        {
            LoadPerformancesAsync().SafeFireAndForget();
        }

        private async Task ShowAddPerformanceForm()
        {
            if (!_authService.IsManager)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    "Недостаточно прав для добавления представлений", "OK");
                return;
            }

            try
            {
                // Навигация на страницу создания представления
                await Shell.Current.GoToAsync("//AddPerformancePage");
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    $"Не удалось открыть форму добавления: {ex.Message}", "OK");
            }
        }

        private async Task ShowEditPerformanceForm(Performance performance)
        {
            if (!_authService.IsManager)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    "Недостаточно прав для редактирования", "OK");
                return;
            }

            if (performance == null) return;

            try
            {
                // Навигация на страницу редактирования
                var parameters = new Dictionary<string, object>
                {
                    { "Performance", performance }
                };
                await Shell.Current.GoToAsync("//EditPerformancePage", parameters);
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    $"Не удалось открыть форму редактирования: {ex.Message}", "OK");
            }
        }

        private async Task DeletePerformanceAsync(Performance performance)
        {
            if (!_authService.IsManager)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    "Недостаточно прав для удаления", "OK");
                return;
            }

            if (performance == null) return;

            bool confirm = await Application.Current.MainPage.DisplayAlert(
                "Удаление представления",
                $"Вы уверены, что хотите удалить '{performance.Title}'?\n\n" +
                "Это действие нельзя отменить.",
                "Да, удалить",
                "Отмена");

            if (confirm)
            {
                try
                {
                    var (success, message) = await _managementService.DeletePerformanceAsync(performance.ID);
                    await Application.Current.MainPage.DisplayAlert(
                        success ? "Успех" : "Ошибка", message, "OK");

                    if (success)
                        await LoadPerformancesAsync();
                }
                catch (Exception ex)
                {
                    await Application.Current.MainPage.DisplayAlert("Ошибка",
                        $"Не удалось удалить представление: {ex.Message}", "OK");
                }
            }
        }

        private async Task TogglePerformanceActiveAsync(Performance performance)
        {
            if (!_authService.IsManager)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    "Недостаточно прав для изменения статуса", "OK");
                return;
            }

            if (performance == null) return;

            try
            {
                var newStatus = !performance.IsActive;
                var (success, message) = await _managementService.UpdatePerformanceAsync(
                    performance.ID, performance.Title, performance.Description, performance.Genre,
                    performance.Duration, performance.PerformanceDate, performance.Price, newStatus);

                await Application.Current.MainPage.DisplayAlert(
                    success ? "Успех" : "Ошибка", message, "OK");

                if (success)
                    await LoadPerformancesAsync();
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    $"Не удалось изменить статус: {ex.Message}", "OK");
            }
        }

        private async Task ShowPerformanceStatsAsync(Performance performance)
        {
            if (!_authService.IsManager)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    "Недостаточно прав для просмотра статистики", "OK");
                return;
            }

            if (performance == null) return;

            try
            {
                var stats = await _managementService.GetPerformanceStatsAsync(performance.ID);

                await Application.Current.MainPage.DisplayAlert(
                    $"Статистика: {performance.Title}",
                    $"🎫 Всего мест: {stats.TotalSeats}\n" +
                    $"✅ Забронировано: {stats.BookedSeats}\n" +
                    $"🆓 Свободно: {stats.AvailableSeats}\n" +
                    $"💰 Выручка: {stats.TotalRevenue} руб.\n" +
                    $"📊 Заполняемость: {((double)stats.BookedSeats / stats.TotalSeats * 100):F1}%",
                    "OK");
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    $"Не удалось загрузить статистику: {ex.Message}", "OK");
            }
        }
    }

    // Класс для действий управления
    public class ManagementAction
    {
        public string Text { get; set; }
        public ICommand Command { get; set; }
        public Color Color { get; set; }
        public Performance Performance { get; set; }
    }
}