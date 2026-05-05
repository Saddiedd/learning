using Meetings.Services.Interfaces;
using System.Windows.Input;

namespace Meetings.ViewModels
{
    public class LoginViewModel : BaseViewModel
    {
        private readonly IAuthService _authService;
        private readonly IDatabaseService _databaseService;

        private string _login = "";
        public string Login
        {
            get => _login;
            set => SetProperty(ref _login, value);
        }

        private string _password = "";
        public string Password
        {
            get => _password;
            set => SetProperty(ref _password, value);
        }

        private string _errorMessage = "";
        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        public ICommand LoginCommand { get; }
        public ICommand GoToRegisterCommand { get; }

        public LoginViewModel(IAuthService authService, IDatabaseService databaseService)
        {
            _authService = authService;
            _databaseService = databaseService;
            LoginCommand = CreateCommand(LoginAsync);
            GoToRegisterCommand = CreateCommand(GoToRegisterAsync);
        }

        private async void LoginAsync()
        {
            IsBusy = true;
            ErrorMessage = "";

            try
            {
                bool success = await _authService.LoginAsync(Login, Password);

                if (success)
                {
                    // ✅ ПРЯМОЕ получение ID из AuthService
                    int userId = _authService.GetCurrentUserId();

                    if (userId > 0)
                    {
                        await Shell.Current.GoToAsync("//mainpage");
                    }
                    else
                    {
                        ErrorMessage = "Ошибка: ID пользователя не получен";
                    }
                }
                else
                {
                    ErrorMessage = "Неверный логин или пароль";
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Ошибка входа: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private async void GoToRegisterAsync()
        {
            await Shell.Current.GoToAsync("registerpage");
        }
    }
}
