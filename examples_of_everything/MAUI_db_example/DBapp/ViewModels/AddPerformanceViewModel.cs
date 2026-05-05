using System.Windows.Input;
using DBapp.Models;
using DBapp.Services;

namespace DBapp.ViewModels
{
    public class AddPerformanceViewModel : BaseViewModel
    {
        private readonly PerformanceManagementService _managementService;

        public Performance NewPerformance { get; set; }
        public DateTime SelectedDate { get; set; }
        public TimeSpan SelectedTime { get; set; }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }

        public AddPerformanceViewModel(PerformanceManagementService managementService)
        {
            _managementService = managementService;

            Title = "Добавить представление";

            // Инициализация нового представления
            NewPerformance = new Performance
            {
                Title = "",
                Description = "",
                Genre = "Драма",
                Duration = 120,
                PerformanceDate = DateTime.Now.AddDays(7),
                Price = 1500,
                TotalSeats = 100,
                IsActive = true
            };

            SelectedDate = DateTime.Now.AddDays(7).Date;
            SelectedTime = new TimeSpan(19, 0, 0);

            SaveCommand = new Command(async () => await SavePerformanceAsync());
            CancelCommand = new Command(async () => await CancelAsync());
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
                NewPerformance.PerformanceDate = SelectedDate + SelectedTime;

                var (success, message, performanceId) = await _managementService.AddPerformanceAsync(
                    NewPerformance.Title,
                    NewPerformance.Description,
                    NewPerformance.Genre,
                    NewPerformance.Duration,
                    NewPerformance.PerformanceDate,
                    NewPerformance.Price,
                    NewPerformance.TotalSeats,
                    NewPerformance.ImageUrl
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
                    $"Не удалось сохранить представление: {ex.Message}", "OK");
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
                "Вы уверены, что хотите отменить создание представления? Все несохраненные данные будут потеряны.",
                "Да, отменить",
                "Продолжить");

            if (confirm)
            {
                await Shell.Current.GoToAsync("..");
            }
        }

        private bool ValidateForm()
        {
            if (string.IsNullOrWhiteSpace(NewPerformance.Title))
            {
                Application.Current.MainPage.DisplayAlert("Ошибка", "Введите название спектакля", "OK");
                return false;
            }

            if (string.IsNullOrWhiteSpace(NewPerformance.Genre))
            {
                Application.Current.MainPage.DisplayAlert("Ошибка", "Выберите жанр", "OK");
                return false;
            }

            if (NewPerformance.Duration <= 0 || NewPerformance.Duration > 480)
            {
                Application.Current.MainPage.DisplayAlert("Ошибка", "Длительность должна быть от 1 до 480 минут", "OK");
                return false;
            }

            if (NewPerformance.Price <= 0 || NewPerformance.Price > 100000)
            {
                Application.Current.MainPage.DisplayAlert("Ошибка", "Цена должна быть от 1 до 100,000 руб.", "OK");
                return false;
            }

            if (NewPerformance.TotalSeats <= 0 || NewPerformance.TotalSeats > 1000)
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