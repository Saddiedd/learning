using DBapp.Models;
using SQLite;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DBapp.Services
{
    public class DatabaseService
    {
        SQLiteAsyncConnection Database;

        public DatabaseService()
        {
        }

        async Task Init()
        {
            if (Database != null)
                return;

            Database = new SQLiteAsyncConnection(Constants.DatabasePath, Constants.Flags);

            // Создаем таблицы для всех моделей
            await Database.CreateTableAsync<Performance>();
            await Database.CreateTableAsync<Seat>();
            await Database.CreateTableAsync<Booking>();
            await Database.CreateTableAsync<User>();
        }

        #region User Methods

        public async Task<List<User>> GetUsersAsync()
        {
            await Init();
            return await Database.Table<User>().ToListAsync();
        }

        public async Task<User> GetUserByIdAsync(int id)
        {
            await Init();
            return await Database.Table<User>()
                .Where(u => u.ID == id)
                .FirstOrDefaultAsync();
        }

        public async Task<User> GetUserByUsernameAsync(string username)
        {
            await Init();
            return await Database.Table<User>()
                .Where(u => u.Username == username)
                .FirstOrDefaultAsync();
        }

        public async Task<int> SaveUserAsync(User user)
        {
            await Init();
            if (user.ID != 0)
                return await Database.UpdateAsync(user);
            else
                return await Database.InsertAsync(user);
        }

        public async Task<int> DeleteUserAsync(User user)
        {
            await Init();
            return await Database.DeleteAsync(user);
        }

        public async Task<bool> DeactivateUserAsync(int userId)
        {
            await Init();
            var user = await GetUserByIdAsync(userId);
            if (user != null)
            {
                user.IsActive = false;
                await SaveUserAsync(user);
                return true;
            }
            return false;
        }

        public async Task<bool> ActivateUserAsync(int userId)
        {
            await Init();
            var user = await GetUserByIdAsync(userId);
            if (user != null)
            {
                user.IsActive = true;
                await SaveUserAsync(user);
                return true;
            }
            return false;
        }

        public async Task<List<User>> GetUsersByRoleAsync(string role)
        {
            await Init();
            return await Database.Table<User>()
                .Where(u => u.Role == role && u.IsActive)
                .ToListAsync();
        }

        public async Task<bool> ChangeUserRoleAsync(int userId, string newRole)
        {
            await Init();
            var user = await GetUserByIdAsync(userId);
            if (user != null)
            {
                user.Role = newRole;
                await SaveUserAsync(user);
                return true;
            }
            return false;
        }

        public async Task<bool> ChangeUserPasswordAsync(int userId, string newPassword)
        {
            await Init();
            var user = await GetUserByIdAsync(userId);
            if (user != null)
            {
                user.Password = newPassword; // В реальном приложении нужно хэшировать!
                await SaveUserAsync(user);
                return true;
            }
            return false;
        }

        public async Task<int> GetUsersCountAsync()
        {
            await Init();
            return await Database.Table<User>().CountAsync();
        }

        public async Task<int> GetActiveUsersCountAsync()
        {
            await Init();
            return await Database.Table<User>()
                .Where(u => u.IsActive)
                .CountAsync();
        }

        #endregion

        #region Performance Methods

        public async Task<List<Performance>> GetPerformancesAsync()
        {
            await Init();
            return await Database.Table<Performance>().ToListAsync();
        }

        public async Task<Performance> GetPerformanceByIdAsync(int id)
        {
            await Init();
            return await Database.Table<Performance>()
                .Where(p => p.ID == id)
                .FirstOrDefaultAsync();
        }

        public async Task<int> SavePerformanceAsync(Performance performance)
        {
            await Init();
            if (performance.ID != 0)
                return await Database.UpdateAsync(performance);
            else
                return await Database.InsertAsync(performance);
        }

        public async Task<int> CreatePerformanceAsync(string title, string description, string genre,
            int duration, DateTime performanceDate, decimal price, int totalSeats, string imageUrl = null)
        {
            await Init();

            var performance = new Performance
            {
                Title = title,
                Description = description,
                Genre = genre,
                Duration = duration,
                PerformanceDate = performanceDate,
                Price = price,
                TotalSeats = totalSeats,
                ImageUrl = imageUrl,
                IsActive = true
            };

            return await SavePerformanceAsync(performance);
        }

        public async Task<bool> UpdatePerformanceAsync(int id, string title, string description,
            string genre, int duration, DateTime performanceDate, decimal price, bool isActive)
        {
            await Init();
            var performance = await GetPerformanceByIdAsync(id);
            if (performance != null)
            {
                performance.Title = title;
                performance.Description = description;
                performance.Genre = genre;
                performance.Duration = duration;
                performance.PerformanceDate = performanceDate;
                performance.Price = price;
                performance.IsActive = isActive;

                await SavePerformanceAsync(performance);
                return true;
            }
            return false;
        }

        public async Task<bool> UpdatePerformanceBasicInfoAsync(int id, string title, string description, string genre)
        {
            await Init();
            var performance = await GetPerformanceByIdAsync(id);
            if (performance != null)
            {
                performance.Title = title;
                performance.Description = description;
                performance.Genre = genre;
                await SavePerformanceAsync(performance);
                return true;
            }
            return false;
        }

        public async Task<bool> UpdatePerformanceDateTimeAsync(int id, DateTime performanceDate, int duration)
        {
            await Init();
            var performance = await GetPerformanceByIdAsync(id);
            if (performance != null)
            {
                performance.PerformanceDate = performanceDate;
                performance.Duration = duration;
                await SavePerformanceAsync(performance);
                return true;
            }
            return false;
        }

        public async Task<bool> UpdatePerformancePricingAsync(int id, decimal price, int totalSeats)
        {
            await Init();
            var performance = await GetPerformanceByIdAsync(id);
            if (performance != null)
            {
                performance.Price = price;
                performance.TotalSeats = totalSeats;
                await SavePerformanceAsync(performance);
                return true;
            }
            return false;
        }

        public async Task<int> DeletePerformanceAsync(Performance performance)
        {
            await Init();
            return await Database.DeleteAsync(performance);
        }

        public async Task<bool> SoftDeletePerformanceAsync(int id)
        {
            await Init();
            var performance = await GetPerformanceByIdAsync(id);
            if (performance != null)
            {
                performance.IsActive = false;
                await SavePerformanceAsync(performance);
                return true;
            }
            return false;
        }

        public async Task<bool> ActivatePerformanceAsync(int id)
        {
            await Init();
            var performance = await GetPerformanceByIdAsync(id);
            if (performance != null)
            {
                performance.IsActive = true;
                await SavePerformanceAsync(performance);
                return true;
            }
            return false;
        }

        public async Task<List<Performance>> GetActivePerformancesAsync()
        {
            await Init();
            return await Database.Table<Performance>()
                .Where(p => p.IsActive && p.PerformanceDate >= DateTime.Now)
                .OrderBy(p => p.PerformanceDate)
                .ToListAsync();
        }

        public async Task<List<Performance>> GetInactivePerformancesAsync()
        {
            await Init();
            return await Database.Table<Performance>()
                .Where(p => !p.IsActive)
                .OrderByDescending(p => p.PerformanceDate)
                .ToListAsync();
        }

        public async Task<List<Performance>> GetPerformancesByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            await Init();
            return await Database.Table<Performance>()
                .Where(p => p.PerformanceDate >= startDate && p.PerformanceDate <= endDate)
                .OrderBy(p => p.PerformanceDate)
                .ToListAsync();
        }

        public async Task<List<Performance>> GetPerformancesByGenreAsync(string genre)
        {
            await Init();
            return await Database.Table<Performance>()
                .Where(p => p.Genre == genre && p.IsActive)
                .OrderBy(p => p.PerformanceDate)
                .ToListAsync();
        }

        public async Task<int> GetPerformancesCountAsync()
        {
            await Init();
            return await Database.Table<Performance>().CountAsync();
        }

        public async Task<int> GetActivePerformancesCountAsync()
        {
            await Init();
            return await Database.Table<Performance>()
                .Where(p => p.IsActive)
                .CountAsync();
        }

        public async Task<int> GetInactivePerformancesCountAsync()
        {
            await Init();
            return await Database.Table<Performance>()
                .Where(p => !p.IsActive)
                .CountAsync();
        }

        #endregion

        #region Seat Methods

        public async Task<List<Seat>> GetSeatsAsync()
        {
            await Init();
            return await Database.Table<Seat>().ToListAsync();
        }

        public async Task<List<Seat>> GetSeatsForPerformanceAsync(int performanceId)
        {
            await Init();
            return await Database.Table<Seat>()
                .Where(s => s.PerformanceID == performanceId)
                .OrderBy(s => s.Row)
                .ThenBy(s => s.Number)
                .ToListAsync();
        }

        public async Task<Seat> GetSeatByIdAsync(int id)
        {
            await Init();
            return await Database.Table<Seat>()
                .Where(s => s.ID == id)
                .FirstOrDefaultAsync();
        }

        public async Task<Seat> GetSeatByPositionAsync(int performanceId, int row, int number)
        {
            await Init();
            return await Database.Table<Seat>()
                .Where(s => s.PerformanceID == performanceId && s.Row == row && s.Number == number)
                .FirstOrDefaultAsync();
        }

        public async Task<int> SaveSeatAsync(Seat seat)
        {
            await Init();
            if (seat.ID != 0)
                return await Database.UpdateAsync(seat);
            else
                return await Database.InsertAsync(seat);
        }

        public async Task<int> DeleteSeatAsync(Seat seat)
        {
            await Init();
            return await Database.DeleteAsync(seat);
        }

        public async Task<bool> IsSeatAvailableAsync(int seatId, int performanceId)
        {
            await Init();
            var booking = await Database.Table<Booking>()
                .Where(b => b.SeatID == seatId &&
                           b.PerformanceID == performanceId &&
                           (b.Status == "Active" || b.Status == "Confirmed"))
                .FirstOrDefaultAsync();
            return booking == null;
        }

        public async Task<int> CreateSeatsForPerformanceAsync(int performanceId, int rows, int seatsPerRow)
        {
            await Init();
            int seatsCreated = 0;

            for (int row = 1; row <= rows; row++)
            {
                for (int seatNum = 1; seatNum <= seatsPerRow; seatNum++)
                {
                    var seat = new Seat
                    {
                        PerformanceID = performanceId,
                        Row = row,
                        Number = seatNum,
                        Sector = GetSectorByRow(row),
                        PriceMultiplier = GetPriceMultiplierByRow(row),
                        IsAvailable = true
                    };

                    await SaveSeatAsync(seat);
                    seatsCreated++;
                }
            }

            return seatsCreated;
        }

        public async Task<int> UpdateSeatAsync(Seat seat)
        {
            await Init();
            if (seat.ID == 0)
                throw new ArgumentException("Seat must have an ID to be updated");

            return await Database.UpdateAsync(seat);
        }

        public async Task<int> UpdateSeatAvailabilityAsync(int seatId, bool isAvailable)
        {
            await Init();
            var seat = await GetSeatByIdAsync(seatId);
            if (seat != null)
            {
                seat.IsAvailable = isAvailable;
                return await UpdateSeatAsync(seat);
            }
            return 0;
        }

        public async Task<int> BulkUpdateSeatsAsync(List<Seat> seats)
        {
            await Init();
            int updatedCount = 0;

            foreach (var seat in seats)
            {
                if (seat.ID != 0)
                {
                    await UpdateSeatAsync(seat);
                    updatedCount++;
                }
            }

            return updatedCount;
        }

       
        public async Task<int> GetTotalSeatsCountAsync(int performanceId)
        {
            await Init();
            return await Database.Table<Seat>()
                .Where(s => s.PerformanceID == performanceId)
                .CountAsync();
        }

        private string GetSectorByRow(int row)
        {
            return row switch
            {
                <= 3 => "Партер VIP",
                <= 6 => "Партер",
                <= 10 => "Бельэтаж",
                <= 15 => "Балкон I",
                _ => "Балкон II"
            };
        }

        private decimal GetPriceMultiplierByRow(int row)
        {
            return row switch
            {
                <= 2 => 2.0m,   // VIP места
                <= 4 => 1.5m,   // Премиум
                <= 7 => 1.2m,   // Хорошие места
                <= 11 => 1.0m,  // Стандартные
                <= 15 => 0.8m,  // Эконом
                _ => 0.6m       // Бюджет
            };
        }

        #endregion

        #region Booking Methods

        public async Task<List<Booking>> GetBookingsAsync()
        {
            await Init();
            return await Database.Table<Booking>()
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();
        }

        public async Task<List<Booking>> GetBookingsForPerformanceAsync(int performanceId)
        {
            await Init();
            return await Database.Table<Booking>()
                .Where(b => b.PerformanceID == performanceId)
                .OrderBy(b => b.SeatID)
                .ToListAsync();
        }

        public async Task<Booking> GetBookingByIdAsync(int id)
        {
            await Init();
            return await Database.Table<Booking>()
                .Where(b => b.ID == id)
                .FirstOrDefaultAsync();
        }

        public async Task<List<Booking>> GetBookingsByCustomerAsync(string customerPhone)
        {
            await Init();
            return await Database.Table<Booking>()
                .Where(b => b.CustomerPhone == customerPhone)
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();
        }

        public async Task<List<Booking>> GetBookingsByCustomerNameAsync(string customerName)
        {
            await Init();
            return await Database.Table<Booking>()
                .Where(b => b.CustomerName.Contains(customerName))
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();
        }

        public async Task<List<Booking>> GetActiveBookingsAsync()
        {
            await Init();
            return await Database.Table<Booking>()
                .Where(b => b.Status == "Active")
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();
        }

        public async Task<List<Booking>> GetConfirmedBookingsAsync()
        {
            await Init();
            return await Database.Table<Booking>()
                .Where(b => b.Status == "Confirmed")
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();
        }

        public async Task<List<Booking>> GetCancelledBookingsAsync()
        {
            await Init();
            return await Database.Table<Booking>()
                .Where(b => b.Status == "Cancelled")
                .OrderByDescending(b => b.BookingDate)
                .ToListAsync();
        }

        public async Task<int> SaveBookingAsync(Booking booking)
        {
            await Init();
            if (booking.ID != 0)
                return await Database.UpdateAsync(booking);
            else
                return await Database.InsertAsync(booking);
        }

        public async Task<int> DeleteBookingAsync(Booking booking)
        {
            await Init();
            return await Database.DeleteAsync(booking);
        }

        public async Task<bool> CreateBookingAsync(Booking booking, List<int> seatIds)
        {
            await Init();

            try
            {
                // Проверяем доступность всех мест
                foreach (var seatId in seatIds)
                {
                    if (!await IsSeatAvailableAsync(seatId, booking.PerformanceID))
                        return false;
                }

                // Создаем брони для каждого места
                foreach (var seatId in seatIds)
                {
                    var seat = await GetSeatByIdAsync(seatId);
                    if (seat == null) continue;

                    var seatBooking = new Booking
                    {
                        PerformanceID = booking.PerformanceID,
                        SeatID = seatId,
                        CustomerName = booking.CustomerName,
                        CustomerPhone = booking.CustomerPhone,
                        CustomerEmail = booking.CustomerEmail,
                        BookingDate = DateTime.Now,
                        TotalPrice = booking.TotalPrice / seatIds.Count,
                        IsConfirmed = booking.IsConfirmed,
                        Status = "Active"
                    };

                    await SaveBookingAsync(seatBooking);

                    // Помечаем место как занятое
                    seat.IsAvailable = false;
                    await UpdateSeatAsync(seat);
                }

                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> CancelBookingAsync(int bookingId)
        {
            await Init();
            var booking = await GetBookingByIdAsync(bookingId);
            if (booking != null)
            {
                booking.Status = "Cancelled";
                await SaveBookingAsync(booking);

                // Освобождаем место
                var seat = await GetSeatByIdAsync(booking.SeatID);
                if (seat != null)
                {
                    seat.IsAvailable = true;
                    await UpdateSeatAsync(seat);
                }

                return true;
            }
            return false;
        }

        public async Task<bool> ConfirmBookingAsync(int bookingId)
        {
            await Init();
            var booking = await GetBookingByIdAsync(bookingId);
            if (booking != null)
            {
                booking.IsConfirmed = true;
                booking.Status = "Confirmed";
                await SaveBookingAsync(booking);
                return true;
            }
            return false;
        }

        public async Task<bool> UpdateBookingStatusAsync(int bookingId, string status)
        {
            await Init();
            var booking = await GetBookingByIdAsync(bookingId);
            if (booking != null)
            {
                booking.Status = status;
                await SaveBookingAsync(booking);
                return true;
            }
            return false;
        }

        public async Task<int> GetBookingsCountAsync()
        {
            await Init();
            return await Database.Table<Booking>().CountAsync();
        }

        public async Task<int> GetBookingsCountForPerformanceAsync(int performanceId)
        {
            await Init();
            return await Database.Table<Booking>()
                .Where(b => b.PerformanceID == performanceId)
                .CountAsync();
        }

        public async Task<decimal> GetTotalRevenueAsync()
        {
            await Init();
            var confirmedBookings = await Database.Table<Booking>()
                .Where(b => b.Status == "Confirmed")
                .ToListAsync();
            return confirmedBookings.Sum(b => b.TotalPrice);
        }

        #endregion

        #region Utility Methods

        public async Task<int> GetAvailableSeatsCountAsync(int performanceId)
        {
            await Init();
            var totalSeats = await Database.Table<Seat>()
                .Where(s => s.PerformanceID == performanceId)
                .CountAsync();

            var bookedSeats = await Database.Table<Booking>()
                .Where(b => b.PerformanceID == performanceId &&
                           (b.Status == "Active" || b.Status == "Confirmed"))
                .CountAsync();

            return totalSeats - bookedSeats;
        }

        public async Task<decimal> CalculateSeatPriceAsync(int performanceId, int seatId)
        {
            await Init();
            var performance = await GetPerformanceByIdAsync(performanceId);
            var seat = await GetSeatByIdAsync(seatId);

            if (performance != null && seat != null)
            {
                return performance.Price * seat.PriceMultiplier;
            }

            return 0;
        }

        public async Task ClearAllDataAsync()
        {
            await Init();
            await Database.DeleteAllAsync<Booking>();
            await Database.DeleteAllAsync<Seat>();
            await Database.DeleteAllAsync<Performance>();
            await Database.DeleteAllAsync<User>();
        }

        public async Task<bool> DatabaseExistsAsync()
        {
            try
            {
                await Init();
                var tables = await Database.QueryScalarsAsync<string>("SELECT name FROM sqlite_master WHERE type='table'");
                return tables.Any();
            }
            catch
            {
                return false;
            }
        }

        public async Task<int> GetDatabaseSizeAsync()
        {
            try
            {
                await Init();
                var size = await Database.ExecuteScalarAsync<int>("SELECT page_count * page_size FROM pragma_page_count(), pragma_page_size()");
                return size;
            }
            catch
            {
                return 0;
            }
        }

        #endregion

        #region Initialization Methods

        public async Task InitializeDefaultUsersAsync()
        {
            await Init();

            var existingUsers = await GetUsersAsync();
            if (!existingUsers.Any())
            {
                // Создаем администратора по умолчанию
                var adminUser = new User
                {
                    Username = "admin",
                    Password = "admin123", // В реальном приложении нужно хэшировать!
                    Role = UserRole.Admin,
                    FullName = "Администратор системы",
                    Email = "admin@theater.local",
                    Phone = "+79990000000",
                    IsActive = true
                };

                // Создаем менеджера
                var managerUser = new User
                {
                    Username = "manager",
                    Password = "manager123",
                    Role = UserRole.Manager,
                    FullName = "Менеджер театра",
                    Email = "manager@theater.local",
                    Phone = "+79991111111",
                    IsActive = true
                };

                // Создаем обычного пользователя
                var regularUser = new User
                {
                    Username = "user",
                    Password = "user123",
                    Role = UserRole.User,
                    FullName = "Обычный пользователь",
                    Email = "user@theater.local",
                    Phone = "+79992222222",
                    IsActive = true
                };

                await SaveUserAsync(adminUser);
                await SaveUserAsync(managerUser);
                await SaveUserAsync(regularUser);
            }
        }

        public async Task<bool> IsFirstRunAsync()
        {
            await Init();
            var userCount = await GetUsersCountAsync();
            return userCount == 0;
        }

        #endregion
    }
}