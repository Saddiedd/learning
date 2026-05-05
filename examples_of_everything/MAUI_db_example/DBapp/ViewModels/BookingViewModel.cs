using System.Collections.ObjectModel;
using System.Windows.Input;
using DBapp.Models;
using DBapp.Services;

namespace DBapp.ViewModels
{
    public class BookingViewModel : BaseViewModel
    {
        private readonly DatabaseService _databaseService;
        private Performance _selectedPerformance;

        public ObservableCollection<Seat> AvailableSeats { get; } = new();
        public ObservableCollection<Seat> SelectedSeats { get; } = new();

        // Команды
        public ICommand LoadSeatsCommand { get; }
        public ICommand SeatSelectedCommand { get; }
        public ICommand BookCommand { get; }

        public Performance SelectedPerformance
        {
            get => _selectedPerformance;
            set => SetProperty(ref _selectedPerformance, value);
        }

        public int SelectedSeatsCount => SelectedSeats.Count;
        public decimal TotalPrice => SelectedSeats.Sum(seat => seat.CalculatedPrice * (_selectedPerformance?.Price ?? 0));

        public BookingViewModel(DatabaseService databaseService)
        {
            _databaseService = databaseService;

            LoadSeatsCommand = new Command(async () => await LoadSeatsAsync());
            SeatSelectedCommand = new Command<Seat>(OnSeatSelected);
            BookCommand = new Command(async () => await BookSeatsAsync());
        }

        private async Task LoadSeatsAsync()
        {
            if (SelectedPerformance == null) return;

            IsBusy = true;

            try
            {
                AvailableSeats.Clear();
                var seats = await _databaseService.GetSeatsForPerformanceAsync(SelectedPerformance.ID);

                foreach (var seat in seats.Where(s => s.IsAvailable))
                {
                    AvailableSeats.Add(seat);
                }
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    $"Не удалось загрузить места: {ex.Message}", "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void OnSeatSelected(Seat seat)
        {
            if (seat == null) return;

            if (SelectedSeats.Contains(seat))
            {
                SelectedSeats.Remove(seat);
            }
            else
            {
                SelectedSeats.Add(seat);
            }

            // Уведомляем об изменении счетчика и цены
            OnPropertyChanged(nameof(SelectedSeatsCount));
            OnPropertyChanged(nameof(TotalPrice));
        }

        private async Task BookSeatsAsync()
        {
            if (SelectedSeats.Count == 0)
            {
                await Application.Current.MainPage.DisplayAlert("Внимание",
                    "Выберите хотя бы одно место", "OK");
                return;
            }

            try
            {
                // Создаем бронирования для каждого выбранного места
                foreach (var seat in SelectedSeats)
                {
                    var booking = new Booking
                    {
                        PerformanceID = SelectedPerformance.ID,
                        SeatID = seat.ID,
                        CustomerName = "Гость", // Здесь можно запросить данные пользователя
                        CustomerPhone = "+7XXX",
                        CustomerEmail = "guest@example.com",
                        TotalPrice = seat.CalculatedPrice * SelectedPerformance.Price,
                        IsConfirmed = true,
                        Status = "Active"
                    };

                    await _databaseService.SaveBookingAsync(booking);

                    // Помечаем место как занятое
                    seat.IsAvailable = false;
                    await _databaseService.UpdateSeatAsync(seat);
                }

                await Application.Current.MainPage.DisplayAlert("Успех",
                    $"Бронь на {SelectedSeats.Count} мест оформлена!", "OK");

                // Очищаем выбранные места
                SelectedSeats.Clear();
                OnPropertyChanged(nameof(SelectedSeatsCount));
                OnPropertyChanged(nameof(TotalPrice));

                // Обновляем список доступных мест
                await LoadSeatsAsync();
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    $"Не удалось оформить бронь: {ex.Message}", "OK");
            }
        }
    }
}