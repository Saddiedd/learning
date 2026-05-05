using DBapp.Models;

namespace DBapp.Services
{
    public class UserManagementService
    {
        private readonly DatabaseService _databaseService;
        private readonly AuthService _authService;

        public UserManagementService(DatabaseService databaseService, AuthService authService)
        {
            _databaseService = databaseService;
            _authService = authService;
        }

        // Получение списка пользователей (только для админов)
        public async Task<List<User>> GetUsersAsync()
        {
            if (!_authService.IsAdmin)
                throw new UnauthorizedAccessException("Недостаточно прав");

            return await _databaseService.GetUsersAsync();
        }

        // Создание пользователя
        public async Task<(bool success, string message)> CreateUserAsync(string username, string password,
            string role, string fullName, string email, string phone)
        {
            if (!_authService.IsAdmin)
                return (false, "Недостаточно прав");

            return await _authService.RegisterAsync(username, password, role, fullName, email, phone);
        }

        // Обновление пользователя
        public async Task<(bool success, string message)> UpdateUserAsync(int userId, string username,
            string role, string fullName, string email, string phone, bool isActive)
        {
            if (!_authService.IsAdmin)
                return (false, "Недостаточно прав");

            try
            {
                var user = await _databaseService.GetUserByIdAsync(userId);
                if (user == null)
                    return (false, "Пользователь не найден");

                // Не позволяем редактировать самого себя
                if (user.ID == _authService.CurrentUser?.ID)
                    return (false, "Нельзя редактировать собственный аккаунт");

                user.Username = username;
                user.Role = role;
                user.FullName = fullName;
                user.Email = email;
                user.Phone = phone;
                user.IsActive = isActive;

                await _databaseService.SaveUserAsync(user);
                return (true, "Пользователь успешно обновлен");
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка обновления: {ex.Message}");
            }
        }

        // Удаление пользователя (мягкое)
        public async Task<(bool success, string message)> DeleteUserAsync(int userId)
        {
            if (!_authService.IsAdmin)
                return (false, "Недостаточно прав");

            try
            {
                // Не позволяем удалить самого себя
                if (userId == _authService.CurrentUser?.ID)
                    return (false, "Нельзя удалить собственный аккаунт");

                var success = await _databaseService.DeactivateUserAsync(userId);
                return success ?
                    (true, "Пользователь успешно удален") :
                    (false, "Пользователь не найден");
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка удаления: {ex.Message}");
            }
        }

        // Смена пароля
        public async Task<(bool success, string message)> ChangePasswordAsync(int userId, string newPassword)
        {
            if (!_authService.IsAdmin && userId != _authService.CurrentUser?.ID)
                return (false, "Недостаточно прав");

            try
            {
                var user = await _databaseService.GetUserByIdAsync(userId);
                if (user == null)
                    return (false, "Пользователь не найден");

                user.Password = newPassword; // В реальном приложении нужно хэшировать
                await _databaseService.SaveUserAsync(user);
                return (true, "Пароль успешно изменен");
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка смены пароля: {ex.Message}");
            }
        }
    }
}