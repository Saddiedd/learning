using DBapp.Models;

namespace DBapp.Services
{
    public class AuthService
    {
        private readonly DatabaseService _databaseService;
        private User _currentUser;

        public User CurrentUser => _currentUser;
        public bool IsLoggedIn => _currentUser != null && _currentUser.IsActive;
        public bool IsAdmin => IsLoggedIn && _currentUser.IsAdmin;
        public bool IsManager => IsLoggedIn && _currentUser.IsManager;

        public AuthService(DatabaseService databaseService)
        {
            _databaseService = databaseService;
        }

        // Вход в систему
        public async Task<(bool success, string message)> LoginAsync(string username, string password)
        {
            try
            {
                var users = await _databaseService.GetUsersAsync();
                var user = users.FirstOrDefault(u =>
                    u.Username == username && u.Password == password && u.IsActive);

                if (user != null)
                {
                    _currentUser = user;
                    return (true, "Успешный вход в систему");
                }

                return (false, "Неверное имя пользователя или пароль");
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка входа: {ex.Message}");
            }
        }

        // Выход из системы
        public void Logout()
        {
            _currentUser = null;
        }

        // Регистрация нового пользователя (только для админов)
        public async Task<(bool success, string message)> RegisterAsync(string username, string password,
            string role, string fullName, string email, string phone)
        {
            if (!IsAdmin)
                return (false, "Недостаточно прав для регистрации пользователей");

            try
            {
                var users = await _databaseService.GetUsersAsync();
                if (users.Any(u => u.Username == username))
                    return (false, "Пользователь с таким именем уже существует");

                var user = new User
                {
                    Username = username,
                    Password = password, // В реальном приложении нужно хэшировать
                    Role = role,
                    FullName = fullName,
                    Email = email,
                    Phone = phone
                };

                await _databaseService.SaveUserAsync(user);
                return (true, "Пользователь успешно зарегистрирован");
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка регистрации: {ex.Message}");
            }
        }

        // Проверка прав доступа
        public bool HasPermission(string requiredRole)
        {
            if (!IsLoggedIn) return false;

            return requiredRole switch
            {
                UserRole.Admin => _currentUser.IsAdmin,
                UserRole.Manager => _currentUser.IsManager,
                UserRole.User => true,
                _ => false
            };
        }

        // Получение информации о текущем пользователе
        public string GetUserInfo()
        {
            return IsLoggedIn ?
                $"{_currentUser.FullName} ({UserRole.GetDisplayName(_currentUser.Role)})" :
                "Не авторизован";
        }
    }
}