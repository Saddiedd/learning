using DBapp.Models;

namespace DBapp.Services
{
    public class PerformanceManagementService
    {
        private readonly DatabaseService _databaseService;

        public PerformanceManagementService(DatabaseService databaseService)
        {
            _databaseService = databaseService;
        }

        #region CRUD Operations

        // CREATE - Добавление нового представления
        public async Task<(bool success, string message, int performanceId)> AddPerformanceAsync(
            string title, string description, string genre, int duration,
            DateTime performanceDate, decimal price, int totalSeats, string imageUrl = null)
        {
            try
            {
                // Валидация данных
                var validationResult = ValidatePerformanceData(title, description, genre, duration, performanceDate, price, totalSeats);
                if (!validationResult.success)
                    return (false, validationResult.message, 0);

                // Создаем представление
                var performanceId = await _databaseService.CreatePerformanceAsync(
                    title, description, genre, duration, performanceDate, price, totalSeats, imageUrl);

                if (performanceId > 0)
                {
                    // Создаем места для представления
                    int rows = CalculateOptimalRows(totalSeats);
                    int seatsPerRow = CalculateSeatsPerRow(totalSeats, rows);

                    await _databaseService.CreateSeatsForPerformanceAsync(performanceId, rows, seatsPerRow);

                    return (true, "Представление успешно добавлено", performanceId);
                }

                return (false, "Не удалось создать представление", 0);
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка при добавлении: {ex.Message}", 0);
            }
        }

        // READ - Получение представлений с фильтрацией
        public async Task<List<Performance>> GetPerformancesAsync(string searchTerm = null,
            string genreFilter = null, bool? activeOnly = true)
        {
            try
            {
                var performances = await _databaseService.GetPerformancesAsync();

                var query = performances.AsQueryable();

                // Фильтр по поисковому запросу
                if (!string.IsNullOrEmpty(searchTerm))
                {
                    query = query.Where(p => p.Title.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                                            p.Description.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                                            p.Genre.Contains(searchTerm, StringComparison.OrdinalIgnoreCase));
                }

                // Фильтр по жанру
                if (!string.IsNullOrEmpty(genreFilter) && genreFilter != "Все жанры")
                {
                    query = query.Where(p => p.Genre == genreFilter);
                }

                // Фильтр по активности
                if (activeOnly.HasValue)
                {
                    query = query.Where(p => p.IsActive == activeOnly.Value);
                }

                // Фильтр по дате (только будущие для активных)
                if (activeOnly == true)
                {
                    query = query.Where(p => p.PerformanceDate >= DateTime.Now);
                }

                return query.OrderBy(p => p.PerformanceDate).ToList();
            }
            catch (Exception ex)
            {
                // Логируем ошибку и возвращаем пустой список
                System.Diagnostics.Debug.WriteLine($"Ошибка получения представлений: {ex.Message}");
                return new List<Performance>();
            }
        }

        // READ - Получение представления по ID
        public async Task<Performance> GetPerformanceByIdAsync(int id)
        {
            try
            {
                return await _databaseService.GetPerformanceByIdAsync(id);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка получения представления: {ex.Message}");
                return null;
            }
        }

        // UPDATE - Редактирование представления
        public async Task<(bool success, string message)> UpdatePerformanceAsync(int id,
            string title, string description, string genre, int duration,
            DateTime performanceDate, decimal price, bool isActive)
        {
            try
            {
                // Валидация данных
                var validationResult = ValidatePerformanceData(title, description, genre, duration, performanceDate, price, 1);
                if (!validationResult.success)
                    return (false, validationResult.message);

                var success = await _databaseService.UpdatePerformanceAsync(
                    id, title, description, genre, duration, performanceDate, price, isActive);

                return success ?
                    (true, "Представление успешно обновлено") :
                    (false, "Представление не найдено");
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка при обновлении: {ex.Message}");
            }
        }

        // UPDATE - Обновление только статуса активности
        public async Task<(bool success, string message)> UpdatePerformanceStatusAsync(int id, bool isActive)
        {
            try
            {
                var performance = await _databaseService.GetPerformanceByIdAsync(id);
                if (performance == null)
                    return (false, "Представление не найдено");

                performance.IsActive = isActive;
                await _databaseService.SavePerformanceAsync(performance);

                return (true, $"Представление {(isActive ? "активировано" : "деактивировано")}");
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка при изменении статуса: {ex.Message}");
            }
        }

        // DELETE - Мягкое удаление (деактивация)
        public async Task<(bool success, string message)> DeletePerformanceAsync(int id)
        {
            try
            {
                var success = await _databaseService.SoftDeletePerformanceAsync(id);
                return success ?
                    (true, "Представление успешно удалено") :
                    (false, "Представление не найдено");
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка при удалении: {ex.Message}");
            }
        }

        // DELETE - Полное удаление (опасно!)
        public async Task<(bool success, string message)> ForceDeletePerformanceAsync(int id)
        {
            try
            {
                var performance = await _databaseService.GetPerformanceByIdAsync(id);
                if (performance == null)
                    return (false, "Представление не найдено");

                // Проверяем есть ли активные брони
                var bookings = await _databaseService.GetBookingsForPerformanceAsync(id);
                var activeBookings = bookings.Where(b => b.Status == "Active" || b.Status == "Confirmed");

                if (activeBookings.Any())
                {
                    return (false, "Нельзя удалить представление с активными бронированиями");
                }

                // Удаляем связанные места
                var seats = await _databaseService.GetSeatsForPerformanceAsync(id);
                foreach (var seat in seats)
                {
                    await _databaseService.DeleteSeatAsync(seat);
                }

                // Удаляем бронирования
                foreach (var booking in bookings)
                {
                    await _databaseService.DeleteBookingAsync(booking);
                }

                // Удаляем представление
                await _databaseService.DeletePerformanceAsync(performance);

                return (true, "Представление полностью удалено");
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка при полном удалении: {ex.Message}");
            }
        }

        #endregion

        #region Utility Methods

        // Валидация данных представления
        private (bool success, string message) ValidatePerformanceData(string title, string description,
            string genre, int duration, DateTime performanceDate, decimal price, int totalSeats)
        {
            if (string.IsNullOrWhiteSpace(title))
                return (false, "Название не может быть пустым");

            if (title.Length > 100)
                return (false, "Название слишком длинное (макс. 100 символов)");

            if (string.IsNullOrWhiteSpace(genre))
                return (false, "Жанр не может быть пустым");

            if (duration <= 0 || duration > 480) // Макс 8 часов
                return (false, "Длительность должна быть от 1 до 480 минут");

            if (performanceDate <= DateTime.Now)
                return (false, "Дата представления должна быть в будущем");

            if (price < 0 || price > 100000) // Макс 100,000 руб
                return (false, "Цена должна быть от 0 до 100,000 руб");

            if (totalSeats <= 0 || totalSeats > 1000) // Макс 1000 мест
                return (false, "Количество мест должно быть от 1 до 1000");

            return (true, "OK");
        }

        // Расчет оптимального количества рядов
        private int CalculateOptimalRows(int totalSeats)
        {
            if (totalSeats <= 50) return 5;
            if (totalSeats <= 100) return 8;
            if (totalSeats <= 200) return 12;
            if (totalSeats <= 300) return 15;
            return 20; // Для больших залов
        }

        // Расчет мест в ряду
        private int CalculateSeatsPerRow(int totalSeats, int rows)
        {
            return (int)Math.Ceiling((double)totalSeats / rows);
        }

        #endregion

        #region Statistics and Analytics

        // Получение статистики по представлению
        public async Task<PerformanceStats> GetPerformanceStatsAsync(int performanceId)
        {
            try
            {
                var performance = await _databaseService.GetPerformanceByIdAsync(performanceId);
                if (performance == null)
                    return null;

                var bookings = await _databaseService.GetBookingsForPerformanceAsync(performanceId);
                var seats = await _databaseService.GetSeatsForPerformanceAsync(performanceId);

                var confirmedBookings = bookings.Where(b => b.Status == "Confirmed").ToList();
                var activeBookings = bookings.Where(b => b.Status == "Active").ToList();

                return new PerformanceStats
                {
                    PerformanceId = performanceId,
                    PerformanceTitle = performance.Title,
                    TotalSeats = seats.Count,
                    BookedSeats = confirmedBookings.Count + activeBookings.Count,
                    ConfirmedBookings = confirmedBookings.Count,
                    ActiveBookings = activeBookings.Count,
                    AvailableSeats = seats.Count(s => s.IsAvailable),
                    TotalRevenue = confirmedBookings.Sum(b => b.TotalPrice),
                    PotentialRevenue = activeBookings.Sum(b => b.TotalPrice),
                    OccupancyRate = seats.Count > 0 ? (double)(confirmedBookings.Count + activeBookings.Count) / seats.Count * 100 : 0
                };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка получения статистики: {ex.Message}");
                return null;
            }
        }

        // Получение общей статистики по всем представлениям
        public async Task<OverallStats> GetOverallStatsAsync()
        {
            try
            {
                var performances = await _databaseService.GetPerformancesAsync();
                var bookings = await _databaseService.GetBookingsAsync();

                var activePerformances = performances.Where(p => p.IsActive && p.PerformanceDate >= DateTime.Now).ToList();
                var confirmedBookings = bookings.Where(b => b.Status == "Confirmed").ToList();

                return new OverallStats
                {
                    TotalPerformances = performances.Count,
                    ActivePerformances = activePerformances.Count,
                    TotalBookings = bookings.Count,
                    ConfirmedBookings = confirmedBookings.Count,
                    TotalRevenue = confirmedBookings.Sum(b => b.TotalPrice),
                    AverageTicketPrice = confirmedBookings.Count > 0 ? confirmedBookings.Average(b => b.TotalPrice) : 0
                };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка получения общей статистики: {ex.Message}");
                return new OverallStats();
            }
        }

        // Получение популярных жанров
        public async Task<List<GenreStats>> GetGenreStatisticsAsync()
        {
            try
            {
                var performances = await _databaseService.GetPerformancesAsync();
                var bookings = await _databaseService.GetBookingsAsync();

                var genreStats = performances
                    .GroupBy(p => p.Genre)
                    .Select(g => new GenreStats
                    {
                        Genre = g.Key,
                        PerformanceCount = g.Count(),
                        TotalBookings = bookings.Count(b => g.Any(p => p.ID == b.PerformanceID)),
                        TotalRevenue = bookings
                            .Where(b => g.Any(p => p.ID == b.PerformanceID) && b.Status == "Confirmed")
                            .Sum(b => b.TotalPrice)
                    })
                    .OrderByDescending(g => g.TotalRevenue)
                    .ToList();

                return genreStats;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка получения статистики по жанрам: {ex.Message}");
                return new List<GenreStats>();
            }
        }

        #endregion

        #region Bulk Operations

        // Массовая активация/деактивация представлений
        public async Task<(bool success, string message)> BulkUpdateStatusAsync(List<int> performanceIds, bool isActive)
        {
            try
            {
                int updatedCount = 0;

                foreach (var id in performanceIds)
                {
                    var result = await UpdatePerformanceStatusAsync(id, isActive);
                    if (result.success)
                        updatedCount++;
                }

                return (true, $"Статус обновлен для {updatedCount} из {performanceIds.Count} представлений");
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка массового обновления: {ex.Message}");
            }
        }

        // Копирование представления (создание на основе существующего)
        public async Task<(bool success, string message, int newPerformanceId)> CopyPerformanceAsync(int sourcePerformanceId, DateTime newDate)
        {
            try
            {
                var sourcePerformance = await _databaseService.GetPerformanceByIdAsync(sourcePerformanceId);
                if (sourcePerformance == null)
                    return (false, "Исходное представление не найдено", 0);

                // Создаем копию с новой датой
                var result = await AddPerformanceAsync(
                    $"{sourcePerformance.Title} (Копия)",
                    sourcePerformance.Description,
                    sourcePerformance.Genre,
                    sourcePerformance.Duration,
                    newDate,
                    sourcePerformance.Price,
                    sourcePerformance.TotalSeats,
                    sourcePerformance.ImageUrl);

                return result;
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка копирования: {ex.Message}", 0);
            }
        }

        #endregion
    }

    #region Statistics Models

    public class PerformanceStats
    {
        public int PerformanceId { get; set; }
        public string PerformanceTitle { get; set; }
        public int TotalSeats { get; set; }
        public int BookedSeats { get; set; }
        public int ConfirmedBookings { get; set; }
        public int ActiveBookings { get; set; }
        public int AvailableSeats { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal PotentialRevenue { get; set; }
        public double OccupancyRate { get; set; }
    }

    public class OverallStats
    {
        public int TotalPerformances { get; set; }
        public int ActivePerformances { get; set; }
        public int TotalBookings { get; set; }
        public int ConfirmedBookings { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal AverageTicketPrice { get; set; }
    }

    public class GenreStats
    {
        public string Genre { get; set; }
        public int PerformanceCount { get; set; }
        public int TotalBookings { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    #endregion
}