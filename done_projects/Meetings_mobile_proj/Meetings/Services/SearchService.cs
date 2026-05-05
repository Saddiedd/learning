using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Meetings.Models;
using Meetings.Services.Interfaces;

namespace Meetings.Services
{
    public class SearchService : ISearchService
    {
        private readonly IDatabaseService _databaseService;

        public SearchService(IDatabaseService databaseService)
        {
            _databaseService = databaseService;
        }

        // Поиск с фильтрами (приоритет: Пол > Имя > Возраст > Интересы)
        public async Task<List<User>> SearchWithFiltersAsync(int userId, SearchFilter filter)
        {
            var allUsers = await _databaseService.GetAllUsersExceptAsync(userId);

            // Исключаем дизлайкнутых пользователей
            var result = new List<User>();
            foreach (var user in allUsers)
            {
                if (!await _databaseService.IsDislikedAsync(userId, user.ID))
                {
                    result.Add(user);
                }
            }

            // ===== ПРИОРИТЕТ 1: ПОЛ =====
            if (!string.IsNullOrEmpty(filter.Gender))
            {
                result = result.Where(u => u.Gender == filter.Gender).ToList();
            }

            // ===== ПРИОРИТЕТ 2: ИМЯ =====
            if (!string.IsNullOrEmpty(filter.Name))
            {
                result = result.Where(u => u.Name.Contains(filter.Name, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            // ===== ПРИОРИТЕТ 3: ВОЗРАСТ =====
            if (filter.AgeMin > 0 && filter.AgeMax > 0)
            {
                result = result.Where(u => u.Age >= filter.AgeMin && u.Age <= filter.AgeMax).ToList();
            }

            // ===== ПРИОРИТЕТ 4: ИНТЕРЕСЫ =====
            if (filter.Interests.Any())
            {
                var withInterests = new List<User>();
                var withoutInterests = new List<User>();

                foreach (var user in result)
                {
                    var profile = await _databaseService.GetUserProfileAsync(user.ID);
                    var userInterests = profile?.Interests?.Split(',').ToList() ?? new List<string>();

                    if (userInterests.Any(i => filter.Interests.Contains(i)))
                    {
                        withInterests.Add(user);
                    }
                    else
                    {
                        withoutInterests.Add(user);
                    }
                }

                // Сначала с интересами, потом без
                result = withInterests.Concat(withoutInterests).ToList();
            }

            return result;
        }
    }
}