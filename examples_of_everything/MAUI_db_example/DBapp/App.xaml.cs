
using DBapp.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DBapp
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();

            // ДАЕМ MAUI СНАЧАЛА ПОЛНОСТЬЮ ИНИЦИАЛИЗИРОВАТЬСЯ
            // Устанавливаем временную заглушку
            MainPage = new ContentPage
            {
                Content = new Label
                {
                    Text = "Загрузка...",
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                }
            };
        }

        protected override async void OnHandlerChanged()
        {
            base.OnHandlerChanged();

            // ТЕПЕРЬ, когда MAUI полностью инициализирован, получаем AppShell через DI
            try
            {
                var appShell = Handler.MauiContext.Services.GetService<AppShell>();
                if (appShell != null)
                {
                    MainPage = appShell;
                    Console.WriteLine("=== AppShell set via DI successfully ===");
                }
                else
                {
                    // Fallback
                    var databaseService = new DatabaseService();
                    var authService = new AuthService(databaseService);
                    MainPage = new AppShell(authService);
                    Console.WriteLine("=== AppShell created manually ===");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"=== Error setting AppShell: {ex.Message} ===");

                // Ultimate fallback
                var databaseService = new DatabaseService();
                var authService = new AuthService(databaseService);
                MainPage = new AppShell(authService);
            }
        }
    }
}
