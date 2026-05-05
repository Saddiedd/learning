using DBapp.Services;
using DBapp.ViewModels;

namespace DBapp.Views
{
    public partial class LoginPage : ContentPage
    {
        private readonly AuthService _authService;

        public LoginPage(AuthService authService)
        {
            InitializeComponent();
            _authService = authService;

#if DEBUG
            // Показываем тестовых пользователей только в debug режиме
            ShowTestUsers = true;
#endif
        }

        public bool ShowTestUsers { get; set; } = false;

        private async void OnLoginClicked(object sender, EventArgs e)
        {
            await LoginAsync(UsernameEntry.Text, PasswordEntry.Text);
        }

        private async void OnTestAdminClicked(object sender, EventArgs e)
        {
            UsernameEntry.Text = "admin";
            PasswordEntry.Text = "admin123";
            await LoginAsync("admin", "admin123");
        }

        private async void OnTestManagerClicked(object sender, EventArgs e)
        {
            UsernameEntry.Text = "manager";
            PasswordEntry.Text = "manager123";
            await LoginAsync("manager", "manager123");
        }

        private async void OnTestUserClicked(object sender, EventArgs e)
        {
            UsernameEntry.Text = "user";
            PasswordEntry.Text = "user123";
            await LoginAsync("user", "user123");
        }

        private async Task LoginAsync(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ShowError("Заполните все поля");
                return;
            }

            LoginButton.IsEnabled = false;
            ErrorLabel.IsVisible = false;

            try
            {
                var (success, message) = await _authService.LoginAsync(username, password);

                if (success)
                {
                    // Успешный вход - переходим на главную страницу
                    await Shell.Current.GoToAsync("//MainPage");
                }
                else
                {
                    ShowError(message);
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка входа: {ex.Message}");
            }
            finally
            {
                LoginButton.IsEnabled = true;
            }
        }

        private void ShowError(string message)
        {
            ErrorLabel.Text = message;
            ErrorLabel.IsVisible = true;
        }
    }
}