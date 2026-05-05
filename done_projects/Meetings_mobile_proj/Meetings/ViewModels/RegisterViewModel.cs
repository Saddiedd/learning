using Meetings.Services.Interfaces;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Input;

namespace Meetings.ViewModels
{
    public class RegisterViewModel : BaseViewModel
    {
        private readonly IAuthService _authService;
        private readonly IDatabaseService _databaseService;

        private string _phone = "";
        public string Phone
        {
            get => _phone;
            set => SetProperty(ref _phone, value);
        }

        private string _email = "";
        public string Email
        {
            get => _email;
            set => SetProperty(ref _email, value);
        }

        private string _password = "";
        public string Password
        {
            get => _password;
            set => SetProperty(ref _password, value);
        }

        private string _confirmPassword = "";
        public string ConfirmPassword
        {
            get => _confirmPassword;
            set => SetProperty(ref _confirmPassword, value);
        }

        // ✅ НОВОЕ: Имя
        private string _name = "";
        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        // ✅ НОВОЕ: Список возрастов
        public ObservableCollection<int> Ages { get; }

        private int _selectedAge = 18;
        public int SelectedAge
        {
            get => _selectedAge;
            set => SetProperty(ref _selectedAge, value);
        }

        // ✅ НОВОЕ: Список полов
        public ObservableCollection<string> Genders { get; }

        private string _selectedGender = "Мужской";
        public string SelectedGender
        {
            get => _selectedGender;
            set => SetProperty(ref _selectedGender, value);
        }

        private string _errorMessage = "";
        public string ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        public ICommand RegisterCommand { get; }
        public ICommand GoToLoginCommand { get; }

        public RegisterViewModel(IAuthService authService, IDatabaseService databaseService)
        {
            _authService = authService;
            _databaseService = databaseService;
            RegisterCommand = CreateCommand(RegisterAsync);
            GoToLoginCommand = CreateCommand(GoToLoginAsync);

            // ✅ Инициализируем списки
            Ages = new ObservableCollection<int>();
            for (int i = 18; i <= 60; i++)
            {
                Ages.Add(i);
            }

            Genders = new ObservableCollection<string>
            {
                "Мужской",
                "Женский"
            };
        }

        private async void RegisterAsync()
        {
            IsBusy = true;
            ErrorMessage = "";
            try
            {
                // ✅ Проверяем подтверждение пароля
                if (Password != ConfirmPassword)
                {
                    ErrorMessage = "Пароли не совпадают";
                    return;
                }

                // ✅ Проверяем минимальную длину пароля
                if (Password.Length < 6)
                {
                    ErrorMessage = "Пароль должен быть не менее 6 символов";
                    return;
                }

                bool success = await _authService.RegisterAsync(
                    Phone,
                    Email,
                    Password,
                    ConfirmPassword,
                    Name,
                    SelectedAge,
                    ConvertGenderToEnglish(SelectedGender));

                if (success)
                {
                    // ✅ Автоматически логинимся после регистрации
                    bool loginSuccess = await _authService.LoginAsync(Email, Password);
                    if (loginSuccess)
                    {
                        Debug.WriteLine("Мы тут");
                        await Shell.Current.GoToAsync("//mainpage");
                    }
                    else
                    {
                        ErrorMessage = "Регистрация успешна, но вход не выполнен. Войдите вручную.";
                        // Предлагаем перейти на страницу входа
                        await Shell.Current.GoToAsync("///loginpage");
                    }
                }
                else
                {
                    ErrorMessage = "Ошибка регистрации. Возможно, email или телефон уже используются.";
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"Ошибка!!!: {ex.Message}";
            }
            finally
            {
                IsBusy = false;
            }
        }

        // ✅ НОВОЕ: Преобразование русского пола в английский для БД
        private string ConvertGenderToEnglish(string russianGender)
        {
            return russianGender == "Мужской" ? "Male" : "Female";
        }

        private async void GoToLoginAsync()
        {
            await Shell.Current.GoToAsync("///loginpage");
        }
    }
}
