using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Meetings.Services.Interfaces
{
    public interface INavigationService
    {

        Task GoToChatAsync(int userId, string returnRoute);

        Task GoToProfileAsync(int userId, string returnRoute);
        Task GoBackAsync();
    }
}
