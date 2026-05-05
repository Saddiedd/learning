using Meetings.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Meetings.Services.Interfaces
{
    public interface IRecommendationService
    {
        Task<List<User>> GetRecommendationsAsync(int userId, int ageMin = 18, int ageMax = 100);
        Task<List<User>> GetUsersByInterestsAsync(int userId, List<string> interests);
        Task<List<User>> GetUsersByAgeRangeAsync(int ageMin, int ageMax);
    }
}
