
using System.Collections.ObjectModel;
using System.Windows.Input;
using DBapp.Models;
using DBapp.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DBapp.ViewModels
{
    public class EditPerformanceViewModel : BaseViewModel
    {
        private readonly PerformanceManagementService _managementService;
        private Performance _performance;

        public Performance Performance
        {
            get => _performance;
            set => SetProperty(ref _performance, value);
        }

        public DateTime SelectedDate { get; set; }
        public TimeSpan SelectedTime { get; set; }

        public ObservableCollection<string> Genres { get; } = new();

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }

        // Конструктор с параметрами для DI
        public EditPerformanceViewModel(PerformanceManagementService managementService)
        {
            _managementService = managementService;

            Title = "Редактировать представление";

            SaveCommand = new Command(async () => await SavePerformanceAsync());
            CancelCommand = new Command(async () => await CancelAsync());

            LoadGenres();
        }

        // Конструктор без параметров
        public EditPerformanceViewModel() : this(GetManagementService())
        {
        }

        private static PerformanceManagementService GetManagementService()
        {
            // Пытаемся получить сервис через DI
            var serviceProvider = Application.Current?.Handler?.MauiContext?.Services;
            if (serviceProvider != null)
            {
                return serviceProvider.GetService<PerformanceManagementService>();
            }

            // Fallback: создаем временный сервис
            var databaseService = new DatabaseService();
            return new PerformanceManagementService(databaseService);
        }

        public void Initialize(Performance performance)
        {
            Performance = performance;
            SelectedDate = performance.PerformanceDate.Date;
            SelectedTime = performance.PerformanceDate.TimeOfDay;
        }

        private async Task SavePerformanceAsync()
        {
            if (IsBusy) return;

            if (!ValidateForm())
                return;

            IsBusy = true;

            try
            {
                // Объединяем дату и время
                Performance.PerformanceDate = SelectedDate + SelectedTime;

                var (success, message) = await _managementService.UpdatePerformanceAsync(
                    Performance.ID,
                    Performance.Title,
                    Performance.Description,
                    Performance.Genre,
                    Performance.Duration,
                    Performance.PerformanceDate,
                    Performance.Price,
                    Performance.IsActive
                );

                if (success)
                {
                    await Application.Current.MainPage.DisplayAlert("Успех", message, "OK");
                    await Shell.Current.GoToAsync("..");
                }
                else
                {
                    await Application.Current.MainPage.DisplayAlert("Ошибка", message, "OK");
                }
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    $"Не удалось сохранить изменения: {ex.Message}", "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task CancelAsync()
        {
            bool confirm = await Application.Current.MainPage.DisplayAlert(
                "Отмена",
                "Вы уверены, что хотите отменить редактирование? Все несохраненные изменения будут потеряны.",
                "Да, отменить",
                "Продолжить");

            if (confirm)
            {
                await Shell.Current.GoToAsync("..");
            }
        }

        private void LoadGenres()
        {
            Genres.Clear();
            Genres.Add("Драма");
            Genres.Add("Комедия");
            Genres.Add("Трагедия");
            Genres.Add("Балет");
            Genres.Add("Опера");
            Genres.Add("Мюзикл");
        }

        private bool ValidateForm()
        {
            if (Performance == null)
            {
                Application.Current.MainPage.DisplayAlert("Ошибка", "Представление не загружено", "OK");
                return false;
            }

            if (string.IsNullOrWhiteSpace(Performance.Title))
            {
                Application.Current.MainPage.DisplayAlert("Ошибка", "Введите название спектакля", "OK");
                return false;
            }

            if (string.IsNullOrWhiteSpace(Performance.Genre))
            {
                Application.Current.MainPage.DisplayAlert("Ошибка", "Выберите жанр", "OK");
                return false;
            }

            if (Performance.Duration <= 0 || Performance.Duration > 480)
            {
                Application.Current.MainPage.DisplayAlert("Ошибка", "Длительность должна быть от 1 до 480 минут", "OK");
                return false;
            }

            if (Performance.Price <= 0 || Performance.Price > 100000)
            {
                Application.Current.MainPage.DisplayAlert("Ошибка", "Цена должна быть от 1 до 100,000 руб.", "OK");
                return false;
            }

            if (Performance.TotalSeats <= 0 || Performance.TotalSeats > 1000)
            {
                Application.Current.MainPage.DisplayAlert("Ошибка", "Количество мест должно быть от 1 до 1000", "OK");
                return false;
            }

            var performanceDate = SelectedDate + SelectedTime;
            if (performanceDate <= DateTime.Now)
            {
                Application.Current.MainPage.DisplayAlert("Ошибка", "Дата представления должна быть в будущем", "OK");
                return false;
            }

            return true;
        }
    }
}
