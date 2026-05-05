
using Microsoft.Extensions.Logging;
using DBapp.Views;
using DBapp.Services;
using DBapp.ViewModels;
using DBapp.Models;

namespace DBapp
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            Console.WriteLine("=== MAUI APP CALLED ===");
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()  // ← ВОТ ЭТУ СТРОКУ ИСПРАВИТЬ
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif

            // Регистрация сервисов
            builder.Services.AddSingleton<DatabaseService>();
            builder.Services.AddSingleton<AuthService>();
            builder.Services.AddSingleton<UserManagementService>();
            builder.Services.AddSingleton<PerformanceManagementService>();

            // Регистрация ViewModels
            builder.Services.AddTransient<MainViewModel>();
            builder.Services.AddTransient<PerformancesViewModel>();
            builder.Services.AddTransient<BookingViewModel>();
            builder.Services.AddTransient<BookingsViewModel>();
            builder.Services.AddTransient<PerformanceManagementViewModel>();
            builder.Services.AddTransient<EditPerformanceViewModel>();
            builder.Services.AddTransient<AddPerformanceViewModel>(); // Добавьте эту строку!

            // Регистрация Views

            builder.Services.AddTransient<MainPage>();
            builder.Services.AddTransient<PerformancesPage>();
            builder.Services.AddTransient<BookingPage>();
            builder.Services.AddTransient<BookingsPage>();
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<AddPerformancePage>();
            builder.Services.AddTransient<EditPerformancePage>();
            builder.Services.AddTransient<PerformanceManagementPage>();
            
            // ✅ Регистрируем AppShell с зависимостями
            builder.Services.AddSingleton<AppShell>();

            var app = builder.Build();

            // Инициализация базы данных и создание тестовых пользователей
            InitializeDatabase(app);

            return app;
        }

        private static async void InitializeDatabase(MauiApp app)
        {
            try
            {
                var databaseService = app.Services.GetService<DatabaseService>();
                if (databaseService != null)
                {
                    // Инициализируем default пользователей
                    await databaseService.InitializeDefaultUsersAsync();

                    // Добавляем тестовые представления если их нет
                    await InitializeSampleData(databaseService);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка инициализации БД: {ex.Message}");
            }
        }

        private static async Task InitializeSampleData(DatabaseService databaseService)
        {
            try
            {
                var performances = await databaseService.GetPerformancesAsync();
                if (!performances.Any())
                {
                    // Создаем тестовые представления
                    var samplePerformances = new[]
                    {
                        new Performance
                        {
                            Title = "Гамлет",
                            Description = "Трагедия Уильяма Шекспира о принце Датском",
                            Genre = "Трагедия",
                            Duration = 180,
                            PerformanceDate = DateTime.Now.AddDays(7).Date + new TimeSpan(19, 0, 0),
                            Price = 1500,
                            TotalSeats = 100,
                            ImageUrl = "hamlet.jpg",
                            IsActive = true
                        },
                        new Performance
                        {
                            Title = "Щелкунчик",
                            Description = "Волшебный балет Петра Чайковского",
                            Genre = "Балет",
                            Duration = 120,
                            PerformanceDate = DateTime.Now.AddDays(14).Date + new TimeSpan(18, 30, 0),
                            Price = 2000,
                            TotalSeats = 120,
                            ImageUrl = "nutcracker.jpg",
                            IsActive = true
                        }
                    };

                    foreach (var performance in samplePerformances)
                    {
                        await databaseService.SavePerformanceAsync(performance);

                        // Создаем места для представления
                        int rows = (int)Math.Ceiling(performance.TotalSeats / 10.0);
                        await databaseService.CreateSeatsForPerformanceAsync(performance.ID, rows, 10);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка создания тестовых данных: {ex.Message}");
            }
        }
    }
}
