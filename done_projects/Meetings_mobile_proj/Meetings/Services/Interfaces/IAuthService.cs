using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Meetings.Models;
namespace Meetings.Services.Interfaces
{
    public interface IAuthService
    {
        Task<bool> RegisterAsync(string phone, string email, string password, string confirmPassword, string name, int age, string gender);
        Task<bool> LoginAsync(string login, string password); // login = email или phone
        Task<string> ValidateCredentialsAsync(string login, string password);

        public void LogOut();
        public int GetCurrentUserId();
    }
}