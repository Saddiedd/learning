using Meetings.Services.Interfaces;
using System.Diagnostics;
namespace Meetings.Services;


public class NavigationService : INavigationService
{
    private string _returnRoute = "mainpage";

    public async Task GoToChatAsync(int userId, string returnRoute)
    {
        _returnRoute = returnRoute;
        Debug.WriteLine($"ROUTE: {_returnRoute}");
        string currentRoute = Shell.Current.CurrentState.Location.OriginalString;
        Debug.WriteLine($"📍 Текущий маршрут: {currentRoute}");
        await Shell.Current.GoToAsync($"chat?userId={userId}");
    }

    public async Task GoToProfileAsync(int userId, string returnRoute)
    {
        _returnRoute = returnRoute;
        Debug.WriteLine($"ROUTE: {_returnRoute}");
        string currentRoute = Shell.Current.CurrentState.Location.OriginalString;
        Debug.WriteLine($"📍 Текущий маршрут: {currentRoute}");
        await Shell.Current.GoToAsync($"userprofile?userId={userId}");
    }

    public async Task GoBackAsync()
    {
        Debug.WriteLine($"BACH: {_returnRoute}");
        await Shell.Current.GoToAsync(_returnRoute);
    }
}
