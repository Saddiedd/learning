using System.Windows.Input;
using Meetings.Models;
using Meetings.Services.Interfaces;

namespace Meetings.ViewModels
{
    public class ProfileViewViewModel : BaseViewModel
    {
        private readonly IAuthService _authService;
        private readonly IDatabaseService _databaseService;

        private string _name = "";
        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        private int _age = 0;
        public int Age
        {
            get => _age;
            set => SetProperty(ref _age, value);
        }

        private string _gender = "";
        public string Gender
        {
            get => _gender;
            set => SetProperty(ref _gender, value);
        }

        private string _bio = "";
        public string Bio
        {
            get => _bio;
            set => SetProperty(ref _bio, value);
        }

        private string _photoPath = "";
        public string PhotoPath
        {
            get => _photoPath;
            set => SetProperty(ref _photoPath, value);
        }

        private string _interestsText = "";
        public string InterestsText
        {
            get => _interestsText;
            set => SetProperty(ref _interestsText, value);
        }

        public ICommand EditCommand { get; }
        public ICommand LogoutCommand { get; }

        public ProfileViewViewModel(IAuthService authService, IDatabaseService databaseService)
        {
            _authService = authService;
            _databaseService = databaseService;
            EditCommand = CreateCommand(OnEditAsync);
            LogoutCommand = CreateCommand(OnLogoutAsync);
        }

        // ✅ ИСПРАВЛЕНО: Асинхронная загрузка профиля
        public async Task LoadProfileAsync()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("📋 ProfileViewViewModel: Начало загрузки профиля");

                // ✅ Получаем userId из Preferences (надёжнее чем из AuthService)
                int userId = Preferences.Default.Get("CurrentUserId", -1);
                System.Diagnostics.Debug.WriteLine($"📋 userId из Preferences: {userId}");

                if (userId == -1)
                {
                    System.Diagnostics.Debug.WriteLine("❌ userId не найден");
                    await Shell.Current.DisplayAlert("Ошибка", "Пользователь не авторизован", "OK");
                    return;
                }

                // ✅ Загружаем пользователя из БД
                var user = await _databaseService.GetUserByIdAsync(userId);
                if (user == null)
                {
                    System.Diagnostics.Debug.WriteLine("❌ Пользователь не найден в БД");
                    await Shell.Current.DisplayAlert("Ошибка", "Пользователь не найден", "OK");
                    return;
                }

                System.Diagnostics.Debug.WriteLine($"✅ Пользователь найден: {user.Name}");

                // ✅ Загружаем профиль
                var profile = await _databaseService.GetUserProfileAsync(userId);
                if (profile == null)
                {
                    System.Diagnostics.Debug.WriteLine("❌ Профиль не найден в БД");
                    // Это не критичная ошибка, просто используем пустые значения
                }

                // ✅ Обновляем UI
                Name = user.Name ?? "Не указано";
                Age = user.Age > 0 ? user.Age : 0;
                Gender = user.Gender == "Male" ? "Мужской" : (user.Gender == "Female" ? "Женский" : "Не указано");

                if (profile != null)
                {
                    Bio = profile.Bio ?? "Не указано";
                    PhotoPath = profile.PhotoPath ?? "";

                    var interests = profile.Interests?.Split(',', System.StringSplitOptions.RemoveEmptyEntries).ToList() ?? new List<string>();
                    InterestsText = interests.Count > 0
                        ? string.Join(", ", interests)
                        : "Не указаны";
                }
                else
                {
                    Bio = "Не указано";
                    PhotoPath = "";
                    InterestsText = "Не указаны";
                }

                System.Diagnostics.Debug.WriteLine("✅ ProfileViewViewModel: Профиль успешно загружен");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ ProfileViewViewModel ошибка: {ex.Message}\n{ex.StackTrace}");
                await Shell.Current.DisplayAlert("Ошибка", $"Ошибка загрузки профиля: {ex.Message}", "OK");
            }
        }

        private async void OnEditAsync()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("📋 Переход на профиль редактирования");
                await Shell.Current.GoToAsync("profileedit");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Ошибка навигации: {ex.Message}");
            }
        }

        private async void OnLogoutAsync()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("📋 Выход из приложения");
                _authService.LogOut();
                // ✅ Переходим на вход
                await Shell.Current.GoToAsync("///loginpage");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Ошибка выхода: {ex.Message}");
            }
        }
    }
}
