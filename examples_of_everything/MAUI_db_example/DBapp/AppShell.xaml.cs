using DBapp.Services;
using DBapp.Views;

namespace DBapp
{
    public partial class AppShell : Shell
    {
        private readonly AuthService _authService;

        public AppShell(AuthService authService)
        {
            InitializeComponent();
            _authService = authService;

            // Регистрируем маршруты
            RegisterRoutes();

            // Проверяем авторизацию при изменении страниц
            this.Navigated += OnNavigated;
        }

        private void RegisterRoutes()
        {
           
            Routing.RegisterRoute("BookingsPage", typeof(BookingsPage));
           
            Routing.RegisterRoute("BookingPage", typeof(BookingPage));
            
            Routing.RegisterRoute("LoginPage", typeof(LoginPage));
            
            Routing.RegisterRoute("AddPerformancePage", typeof(AddPerformancePage));
            
            Routing.RegisterRoute("EditPerformancePage", typeof(EditPerformancePage));
            
            Routing.RegisterRoute("PerformanceManagementPage", typeof(PerformanceManagementPage));
            
            

        }

        private async void OnNavigated(object sender, ShellNavigatedEventArgs e)
        {
            var currentLocation = e.Current?.Location?.OriginalString;

            // Если пользователь не авторизован и пытается получить доступ к защищенным страницам
            if (!_authService.IsLoggedIn &&
                currentLocation != "//LoginPage" &&
                !currentLocation.Contains("LoginPage"))
            {
                await GoToAsync("//LoginPage");
            }
        }

        // УДАЛЯЕМ этот метод или исправляем его:
        // public async Task<bool> SafeGoToAsync(string route)
        // {
        //     if (!_authService.IsLoggedIn && route != "//LoginPage")
        //     {
        //         await DisplayAlert("Ошибка", "Требуется авторизация", "OK");
        //         await GoToAsync("//LoginPage");
        //         return false;
        //     }
        //     return await GoToAsync(route); // ❌ Ошибка: GoToAsync возвращает void
        // }

        // Вместо этого можно использовать такой метод:
        public async Task<bool> SafeNavigateAsync(string route)
        {
            if (!_authService.IsLoggedIn && route != "//LoginPage")
            {
                await DisplayAlert("Ошибка", "Требуется авторизация", "OK");
                await GoToAsync("//LoginPage");
                return false;
            }

            await GoToAsync(route);
            return true;
        }

        protected override async void OnHandlerChanged()
        {
            base.OnHandlerChanged();

            // При запуске приложения проверяем авторизацию
            if (!_authService.IsLoggedIn)
            {
                await GoToAsync("//LoginPage");
            }
        }
    }
}