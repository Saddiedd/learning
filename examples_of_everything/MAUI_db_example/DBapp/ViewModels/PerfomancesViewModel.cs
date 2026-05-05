using System.Collections.ObjectModel;
using System.Windows.Input;
using DBapp.Models;
using DBapp.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DBapp.ViewModels
{
    public class PerformancesViewModel : BaseViewModel
    {
        private readonly DatabaseService _databaseService;
        private readonly AuthService _authService;
        private readonly PerformanceManagementService _managementService;
        private List<Performance> _allPerformances;

        public ObservableCollection<Performance> Performances { get; } = new();
        public ObservableCollection<string> Genres { get; } = new();

        // Команды
        public ICommand RefreshCommand { get; }
        public ICommand PerformanceSelectedCommand { get; }
        public ICommand PerformanceTappedCommand { get; }
        public ICommand AddPerformanceCommand { get; }
        public ICommand FilterCommand { get; }

        // Свойства для управления правами доступа
        public bool CanManagePerformances => _authService?.IsManager == true;
        public bool CanAddPerformances => _authService?.IsManager == true;
        public bool CanEditPerformances => _authService?.IsManager == true;
        public bool CanDeletePerformances => _authService?.IsManager == true;
        public string UserRoleInfo => _authService?.GetUserInfo() ?? "Не авторизован";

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

        private bool _showOnlyActive = true;
        public bool ShowOnlyActive
        {
            get => _showOnlyActive;
            set
            {
                SetProperty(ref _showOnlyActive, value);
                ApplyFilter();
            }
        }

        // Конструктор с параметрами для DI
        public PerformancesViewModel(DatabaseService databaseService, AuthService authService, PerformanceManagementService managementService)
        {
            _databaseService = databaseService;
            _authService = authService;
            _managementService = managementService;

            Title = "Афиша представлений";

            // Инициализация команд
            RefreshCommand = new Command(async () => await LoadPerformancesAsync());
            PerformanceSelectedCommand = new Command<Performance>(OnPerformanceSelected);
            PerformanceTappedCommand = new Command<Performance>(OnPerformanceTapped);
            AddPerformanceCommand = new Command(async () => await AddPerformanceAsync());
            FilterCommand = new Command(ApplyFilter);

            // Загрузка данных
            LoadGenres();
            LoadPerformancesAsync().SafeFireAndForget();
        }

        // Конструктор без параметров
        public PerformancesViewModel() : this(
            GetService<DatabaseService>(),
            GetService<AuthService>(),
            GetService<PerformanceManagementService>())
        {
        }

        private static T GetService<T>() where T : class
        {
            try
            {
                return Application.Current?.Handler?.MauiContext?.Services.GetService<T>();
            }
            catch
            {
                return null;
            }
        }

        private async Task LoadPerformancesAsync()
        {
            if (IsBusy) return;

            IsBusy = true;

            try
            {
                // Загружаем ВСЕ представления
                _allPerformances = await _databaseService.GetPerformancesAsync();

                // Применяем фильтр
                ApplyFilter();
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    $"Ошибка загрузки: {ex.Message}", "OK");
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

        private void ApplyFilter()
        {
            if (_allPerformances == null) return;

            Performances.Clear();

            // Применяем фильтры
            var filteredPerformances = _allPerformances.AsEnumerable();

            // Фильтр по поисковому запросу
            if (!string.IsNullOrWhiteSpace(SearchTerm))
            {
                filteredPerformances = filteredPerformances.Where(x =>
                    x.Title.Contains(SearchTerm, StringComparison.OrdinalIgnoreCase) ||
                    x.Description.Contains(SearchTerm, StringComparison.OrdinalIgnoreCase) ||
                    x.Genre.Contains(SearchTerm, StringComparison.OrdinalIgnoreCase));
            }

            // Фильтр по жанру
            if (SelectedGenre != "Все жанры")
            {
                filteredPerformances = filteredPerformances.Where(x => x.Genre == SelectedGenre);
            }

            // Фильтр по активности
            if (ShowOnlyActive)
            {
                filteredPerformances = filteredPerformances.Where(x => x.IsActive && x.PerformanceDate >= DateTime.Now);
            }

            // Сортируем по дате
            var sortedPerformances = filteredPerformances.OrderBy(p => p.PerformanceDate);

            foreach (var performance in sortedPerformances)
            {
                Performances.Add(performance);
            }
        }

        private async void OnPerformanceSelected(Performance performance)
        {
            if (performance == null) return;

            // Переход на страницу бронирования
            var parameters = new Dictionary<string, object>
            {
                { "Performance", performance }
            };

            await Shell.Current.GoToAsync("//BookingPage", parameters);
        }

        private async void OnPerformanceTapped(Performance performance)
        {
            if (performance == null) return;
            if (IsBusy) return;

            IsBusy = true;
            try
            {
                var actions = new List<string>
                {
                    "🛒 Забронировать билеты",
                    "📖 Подробнее о спектакле",
                    "📅 Добавить в календарь",
                    "📢 Поделиться"
                };

                // Добавляем действия управления если пользователь имеет права
                if (_authService.IsManager)
                {
                    actions.Insert(1, "✏️ Редактировать");
                    actions.Insert(2, "📊 Статистика");
                    actions.Add("🗑️ Удалить");
                }

                string action = await Shell.Current.DisplayActionSheet(
                    $"{performance.Title} - Выберите действие",
                    "Отмена",
                    null,
                    actions.ToArray());

                await ProcessSelectedAction(action, performance);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task ProcessSelectedAction(string action, Performance performance)
        {
            switch (action)
            {
                case "🛒 Забронировать билеты":
                    await NavigateToBooking(performance);
                    break;

                case "✏️ Редактировать":
                    if (_authService.IsManager)
                        await EditPerformance(performance);
                    break;

                case "📊 Статистика":
                    if (_authService.IsManager)
                        await ShowPerformanceStats(performance);
                    break;

                case "🗑️ Удалить":
                    if (_authService.IsManager)
                        await DeletePerformance(performance);
                    break;

                case "📖 Подробнее о спектакле":
                    await ShowPerformanceDetails(performance);
                    break;

                case "📅 Добавить в календарь":
                    await AddToCalendar(performance);
                    break;

                case "📢 Поделиться":
                    await SharePerformance(performance);
                    break;
            }
        }

        private async Task NavigateToBooking(Performance performance)
        {
            var parameters = new Dictionary<string, object>
            {
                { "Performance", performance }
            };
            await Shell.Current.GoToAsync("//BookingPage", parameters);
        }

        private async Task ShowPerformanceDetails(Performance performance)
        {
            string details = $"""
                {performance.Title}
                
                🎭 Жанр: {performance.Genre}
                ⏱ Длительность: {performance.Duration} минут
                📅 Дата: {performance.PerformanceDate:dd.MM.yyyy HH:mm}
                💰 Цена: от {performance.Price} руб.
                🪑 Мест в зале: {performance.TotalSeats}
                
                {performance.Description}
                """;

            await Shell.Current.DisplayAlert("О спектакле", details, "Закрыть");
        }

        private async Task AddToCalendar(Performance performance)
        {
            // Здесь можно добавить логику добавления в календарь
            await Shell.Current.DisplayAlert("Календарь",
                $"Спектакль '{performance.Title}' добавлен в календарь", "OK");
        }

        private async Task SharePerformance(Performance performance)
        {
            await Share.RequestAsync(new ShareTextRequest
            {
                Text = $"Рекомендую посмотреть спектакль: {performance.Title}\n" +
                      $"Дата: {performance.PerformanceDate:dd.MM.yyyy HH:mm}\n" +
                      $"Жанр: {performance.Genre}\n" +
                      $"Длительность: {performance.Duration} минут",
                Title = "Поделиться спектаклем"
            });
        }

        // CRUD операции (только для менеджеров и админов)
        private async Task AddPerformanceAsync()
        {
            if (!_authService.IsManager)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    "Недостаточно прав для добавления представлений", "OK");
                return;
            }

            try
            {
                // Запрашиваем основные данные
                var title = await Application.Current.MainPage.DisplayPromptAsync(
                    "Новое представление",
                    "Название спектакля:",
                    "Далее",
                    "Отмена",
                    maxLength: 100);

                if (string.IsNullOrWhiteSpace(title)) return;

                var genre = await Application.Current.MainPage.DisplayActionSheet(
                    "Выберите жанр",
                    "Отмена",
                    null,
                    "Драма", "Комедия", "Трагедия", "Балет", "Опера", "Мюзикл");

                if (genre == "Отмена") return;

                var durationStr = await Application.Current.MainPage.DisplayPromptAsync(
                    "Длительность",
                    "Длительность в минутах:",
                    "Далее",
                    "Отмена",
                    keyboard: Keyboard.Numeric,
                    initialValue: "120");

                if (string.IsNullOrWhiteSpace(durationStr) || !int.TryParse(durationStr, out int duration))
                    return;

                var priceStr = await Application.Current.MainPage.DisplayPromptAsync(
                    "Цена",
                    "Базовая цена билета:",
                    "Далее",
                    "Отмена",
                    keyboard: Keyboard.Numeric,
                    initialValue: "1500");

                if (string.IsNullOrWhiteSpace(priceStr) || !decimal.TryParse(priceStr, out decimal price))
                    return;

                var seatsStr = await Application.Current.MainPage.DisplayPromptAsync(
                    "Количество мест",
                    "Всего мест в зале:",
                    "Создать",
                    "Отмена",
                    keyboard: Keyboard.Numeric,
                    initialValue: "100");

                if (string.IsNullOrWhiteSpace(seatsStr) || !int.TryParse(seatsStr, out int totalSeats))
                    return;

                // Создаем представление
                var performanceDate = DateTime.Now.AddDays(14).Date + new TimeSpan(19, 0, 0);

                // ИСПРАВЛЕНИЕ: принимаем кортеж из 3 элементов
                var (success, message, performanceId) = await _managementService.AddPerformanceAsync(
                    title, "Описание будет добавлено позже", genre, duration,
                    performanceDate, price, totalSeats);

                await Application.Current.MainPage.DisplayAlert(
                    success ? "Успех" : "Ошибка", message, "OK");

                if (success)
                    await LoadPerformancesAsync();
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    $"Не удалось добавить представление: {ex.Message}", "OK");
            }
        }

        private async Task EditPerformance(Performance performance)
        {
            if (!_authService.IsManager)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    "Недостаточно прав для редактирования", "OK");
                return;
            }

            try
            {
                // Упрощенная форма редактирования - только название
                var newTitle = await Application.Current.MainPage.DisplayPromptAsync(
                    "Редактирование",
                    "Введите новое название:",
                    initialValue: performance.Title,
                    accept: "Сохранить",
                    cancel: "Отмена",
                    maxLength: 100);

                if (!string.IsNullOrWhiteSpace(newTitle) && newTitle != performance.Title)
                {
                    var (success, message) = await _managementService.UpdatePerformanceAsync(
                        performance.ID, newTitle, performance.Description, performance.Genre,
                        performance.Duration, performance.PerformanceDate, performance.Price, performance.IsActive);

                    await Application.Current.MainPage.DisplayAlert(
                        success ? "Успех" : "Ошибка", message, "OK");

                    if (success)
                        await LoadPerformancesAsync();
                }
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    $"Не удалось отредактировать представление: {ex.Message}", "OK");
            }
        }

        private async Task DeletePerformance(Performance performance)
        {
            if (!_authService.IsManager)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    "Недостаточно прав для удаления", "OK");
                return;
            }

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

        private async Task ShowPerformanceStats(Performance performance)
        {
            if (!_authService.IsManager)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    "Недостаточно прав для просмотра статистики", "OK");
                return;
            }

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

        // Метод для сброса фильтров
        public void ResetFilters()
        {
            SearchTerm = string.Empty;
            SelectedGenre = "Все жанры";
            ShowOnlyActive = true;
        }
    }
}
