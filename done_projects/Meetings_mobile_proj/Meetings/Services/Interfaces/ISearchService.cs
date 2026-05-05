using Meetings.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Meetings.Services.Interfaces
{
    public class SearchFilter
    {
        public string Gender { get; set; } // "Male", "Female"
        public string Name { get; set; }
        public int AgeMin { get; set; }
        public int AgeMax { get; set; }
        public List<string> Interests { get; set; } = new();
    }

    public interface ISearchService
    {
        Task<List<User>> SearchWithFiltersAsync(int userId, SearchFilter filter);
    }
}