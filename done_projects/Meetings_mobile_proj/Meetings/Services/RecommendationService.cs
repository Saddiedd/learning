using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Meetings.Models;
using Meetings.Services.Interfaces;
using System.Diagnostics;

namespace Meetings.Services
{
    public class RecommendationService : IRecommendationService
    {
        private readonly IDatabaseService _databaseService;

        public RecommendationService(IDatabaseService databaseService)
        {
            _databaseService = databaseService;
        }

        // Получить рекомендации на основе интересов и возраста
        public async Task<List<User>> GetRecommendationsAsync(int userId, int ageMin = 18, int ageMax = 100)
        {
            try
            {
                Debug.WriteLine("📋 RecommendationService: Начало GetRecommendationsAsync");

                var currentUser = await _databaseService.GetUserByIdAsync(userId);
                if (currentUser == null)
                {
                    Debug.WriteLine("❌ RecommendationService: текущий пользователь не найден");
                    return new List<User>();
                }

                Debug.WriteLine($"✅ RecommendationService: пользователь найден {currentUser.Name}");

                // Получаем всех пользователей кроме текущего и заблокированных
                var allUsers = await _databaseService.GetAllUsersExceptAsync(userId);
                Debug.WriteLine($"✅ RecommendationService: найдено {allUsers.Count} пользователей");

                // Получаем профиль текущего юзера (его интересы)
                var userProfile = await _databaseService.GetUserProfileAsync(userId);
                var userInterests = userProfile?.Interests?.Split(',').ToList() ?? new List<string>();

                // Фильтруем по возрасту
                var filtered = allUsers
                    .Where(u => u.Age >= ageMin && u.Age <= ageMax)
                    .ToList();

                Debug.WriteLine($"✅ RecommendationService: отфильтровано по возрасту {filtered.Count}");

                // Исключаем тех, кого уже отклонили (дизлайк)
                var dislikedUsers = new List<int>();
                foreach (var user in filtered)
                {
                    if (await _databaseService.IsDislikedAsync(userId, user.ID))
                        dislikedUsers.Add(user.ID);
                }

                filtered = filtered.Where(u => !dislikedUsers.Contains(u.ID)).ToList();
                Debug.WriteLine($"✅ RecommendationService: после дизлайков {filtered.Count}");

                // ✅ ИСПРАВЛЕНО: Подсчитываем интересы БЕЗ async в OrderBy
                var recommendedWithScore = new List<(User user, int score)>();

                foreach (var user in filtered)
                {
                    var matchedCount = await GetMatchedInterestsCount(user.ID, userInterests);
                    recommendedWithScore.Add((user, matchedCount));
                }

                // ✅ Теперь сортируем по уже подсчитанным оценкам
                var recommended = recommendedWithScore
                    .OrderByDescending(x => x.score)
                    .Select(x => x.user)
                    .ToList();

                Debug.WriteLine($"✅ RecommendationService: возвращаем {recommended.Count} рекомендаций");
                return recommended;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ RecommendationService.GetRecommendationsAsync ошибка: {ex.Message}\n{ex.StackTrace}");
                return new List<User>();
            }
        }

        // Получить пользователей по интересам
        public async Task<List<User>> GetUsersByInterestsAsync(int userId, List<string> interests)
        {
            try
            {
                var allUsers = await _databaseService.GetAllUsersExceptAsync(userId);
                var result = new List<User>();

                foreach (var user in allUsers)
                {
                    var profile = await _databaseService.GetUserProfileAsync(user.ID);
                    if (profile != null)
                    {
                        var userInterests = profile.Interests?.Split(',').ToList() ?? new List<string>();
                        if (userInterests.Any(i => interests.Contains(i)))
                        {
                            result.Add(user);
                        }
                    }
                }

                return result;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ RecommendationService.GetUsersByInterestsAsync ошибка: {ex.Message}");
                return new List<User>();
            }
        }

        // Получить пользователей по возрастному диапазону
        public async Task<List<User>> GetUsersByAgeRangeAsync(int ageMin, int ageMax)
        {
            try
            {
                var allUsers = await _databaseService.GetUsersAsync();
                return allUsers
                    .Where(u => u.Age >= ageMin && u.Age <= ageMax && !u.IsBlocked)
                    .ToList();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ RecommendationService.GetUsersByAgeRangeAsync ошибка: {ex.Message}");
                return new List<User>();
            }
        }

        // ✅ Вспомогательный метод: сколько совпадающих интересов
        private async Task<int> GetMatchedInterestsCount(int userId, List<string> currentUserInterests)
        {
            try
            {
                var profile = await _databaseService.GetUserProfileAsync(userId);
                if (profile == null)
                    return 0;

                var userInterests = profile.Interests?.Split(',').ToList() ?? new List<string>();
                return userInterests.Count(i => currentUserInterests.Contains(i));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ GetMatchedInterestsCount ошибка: {ex.Message}");
                return 0;
            }
        }
    }
}
