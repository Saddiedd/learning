using Meetings.Models;
using Meetings.Services.Interfaces;
using Microsoft.Maui.Storage;
using System;
using System.Data;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Meetings.Services
{
    public class AuthService : IAuthService
    {
        private readonly IDatabaseService _databaseService;
        private int _currentUserId;

        public AuthService(IDatabaseService databaseService)
        {
            _databaseService = databaseService;
            _currentUserId = Preferences.Get("CurrentUserId", 0);
        }

        // Регистрация
        public async Task<bool> RegisterAsync(
            string phone,
            string email,
            string password,
            string confirmPassword,
            string name,
            int age,
            string gender)
        {
            string e;
            // Добавляем валидацию всех полей
            if (string.IsNullOrWhiteSpace(phone) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password) ||
                string.IsNullOrWhiteSpace(confirmPassword) ||
                string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            if (password != confirmPassword)
            {
                return false;
            }

            if (password.Length < 6)
            {
                return false;
            }

            // Проверяем возраст
            if (age < 18 || age > 60)
            {
                return false;
            }

            if (await _databaseService.UserExistsAsync(email) ||
                await _databaseService.UserExistsAsync(phone))
            {
                return false;
            }

            try
            {
                // Создаём User с полями
                string hashedPassword = HashPassword(password);
                var newUser = new User
                {
                    Phone = phone,
                    Email = email,
                    Password = hashedPassword,
                    Name = name,        
                    Age = age,          
                    Gender = gender,    
                    Role = "User",
                    IsBlocked = false,
                    Warnings = 0
                };

                int result = await _databaseService.AddUserAsync(newUser);

                if (result > 0)
                {
                    // Создаём профиль для нового пользователя
                    var profile = new UserProfile
                    {
                        UserID = newUser.ID,
                        PhotoPath = "",
                        Bio = "",
                        Interests = "",
                        CreatedAt = DateTime.Now,
                        UpdatedAt = DateTime.Now,
                        ProfileChangeStatus = "Approved"
                    };

                    await _databaseService.AddUserProfileAsync(profile);
                    _currentUserId = newUser.ID;
   
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Registration error: {ex.Message}");
                return false;
            }
        }


        // Вход
        public async Task<bool> LoginAsync(string login, string password)
        {
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
                return false;


            try
            {
                var user = await _databaseService.GetUserByLoginAsync(login);

                if (user == null)
                    return false;

                // Проверяем пароль
                if (VerifyPassword(password, user.Password))
                {
                    // Проверяем, не заблокирован ли юзер
                    if (user.IsBlocked)
                    {
                        Debug.WriteLine("User is blocked");
                        return false;
                    }

                    if (Shell.Current is AppShell appShell)
                    {
                        Debug.WriteLine("ИЗ AUTHSERVICE");
                        appShell.ShowMainTabs(true);
                    }
                    _currentUserId = user.ID;
                    Preferences.Default.Set("CurrentUserId", user.ID);
                    Preferences.Default.Set("userRole", user.Role);
                    Preferences.Default.Set("userName", user.Name);
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Login error: {ex.Message}");
                return false;
            }
        }

        // Проверка учетных данных (внутренний метод)
        public async Task<string> ValidateCredentialsAsync(string login, string password)
        {
            var user = await _databaseService.GetUserByLoginAsync(login);

            if (user == null)
                return "User not found";

            if (!VerifyPassword(password, user.Password))
                return "Invalid password";

            if (user.IsBlocked)
                return "User is blocked";

            return "Valid";
        }

        // ===== ХЕШИРОВАНИЕ ПАРОЛЯ =====
        private string HashPassword(string password)
        {
            using (var sha256 = SHA256.Create())
            {
                var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToBase64String(hashedBytes);
            }
        }

        private bool VerifyPassword(string password, string hash)
        {
            var hashOfInput = HashPassword(password);
            return hashOfInput == hash;
        }

        // Получить текущего юзера
        

        public void LogOut()
        {
           

            _currentUserId = 0;
            Preferences.Remove("CurrentUserId");
            Preferences.Remove("userRole");
            Preferences.Remove("userName");
            Application.Current.MainPage = new AppShell();
        }

        public int GetCurrentUserId() => _currentUserId;
      
    }
}