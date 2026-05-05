using System.Collections.ObjectModel;
using System.Windows.Input;
using DBapp.Models;
using DBapp.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DBapp.ViewModels
{
    public class BookingsViewModel : BaseViewModel
    {
        private readonly DatabaseService _databaseService;

        public ObservableCollection<Booking> Bookings { get; } = new();
        public ObservableCollection<BookingGroup> GroupedBookings { get; } = new();

        public ICommand LoadBookingsCommand { get; }
        public ICommand CancelBookingCommand { get; }
        public ICommand RefreshCommand { get; }

        public BookingsViewModel(DatabaseService databaseService)
        {
            _databaseService = databaseService;
            Title = "Мои бронирования";

            LoadBookingsCommand = new Command(async () => await LoadBookingsAsync());
            CancelBookingCommand = new Command<Booking>(async (booking) => await CancelBookingAsync(booking));
            RefreshCommand = new Command(async () => await LoadBookingsAsync());

            LoadBookingsAsync().SafeFireAndForget();
        }

        // Конструктор без параметров
        public BookingsViewModel() : this(GetService<DatabaseService>())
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

        private async Task LoadBookingsAsync()
        {
            if (IsBusy) return;

            IsBusy = true;

            try
            {
                Bookings.Clear();
                GroupedBookings.Clear();

                // Загружаем все бронирования
                var bookings = await _databaseService.GetBookingsAsync();

                // Группируем по статусу
                var activeBookings = bookings.Where(b => b.Status == "Active" || b.Status == "Confirmed")
                                           .OrderByDescending(b => b.BookingDate);
                var cancelledBookings = bookings.Where(b => b.Status == "Cancelled")
                                              .OrderByDescending(b => b.BookingDate);
                var completedBookings = bookings.Where(b => b.Status == "Completed")
                                              .OrderByDescending(b => b.BookingDate);

                // Добавляем в ObservableCollection
                foreach (var booking in activeBookings)
                {
                    Bookings.Add(booking);
                }

                // Создаем группы для отображения
                if (activeBookings.Any())
                {
                    GroupedBookings.Add(new BookingGroup("Активные брони", activeBookings));
                }

                if (cancelledBookings.Any())
                {
                    GroupedBookings.Add(new BookingGroup("Отмененные брони", cancelledBookings));
                }

                if (completedBookings.Any())
                {
                    GroupedBookings.Add(new BookingGroup("Завершенные брони", completedBookings));
                }
            }
            catch (Exception ex)
            {
                await Application.Current.MainPage.DisplayAlert("Ошибка",
                    $"Не удалось загрузить бронирования: {ex.Message}", "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async Task CancelBookingAsync(Booking booking)
        {
            if (booking == null) return;

            bool confirm = await Application.Current.MainPage.DisplayAlert(
                "Отмена брони",
                $"Вы уверены, что хотите отменить бронь на место {booking.SeatID}?",
                "Да, отменить",
                "Нет");

            if (confirm)
            {
                try
                {
                    var success = await _databaseService.CancelBookingAsync(booking.ID);
                    if (success)
                    {
                        await Application.Current.MainPage.DisplayAlert("Успех",
                            "Бронь успешно отменена", "OK");

                        // Обновляем список
                        await LoadBookingsAsync();
                    }
                }
                catch (Exception ex)
                {
                    await Application.Current.MainPage.DisplayAlert("Ошибка",
                        $"Не удалось отменить бронь: {ex.Message}", "OK");
                }
            }
        }
    }

    // Класс для группировки бронирований
    public class BookingGroup : List<Booking>
    {
        public string Title { get; set; }

        public BookingGroup(string title, IEnumerable<Booking> bookings) : base(bookings)
        {
            Title = title;
        }
    }
}

// Расширение для безопасного вызова асинхронных методов
public static class TaskExtensions
{
    public static async void SafeFireAndForget(this Task task,
        bool returnToCallingContext = true,
        Action<Exception> onException = null)
    {
        try
        {
            await task.ConfigureAwait(returnToCallingContext);
        }
        catch (Exception ex) when (onException != null)
        {
            onException(ex);
        }
    }
}