using Meetings.Views;
using Microsoft.Maui.Controls.Internals;
using System.Diagnostics;

namespace Meetings
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            RegisterRoutes();
            Navigating += OnNavigating;
        }

        private void RegisterRoutes()
        {
            // Основные страницы
            Routing.RegisterRoute("loginpage", typeof(LoginPage));
            
            Routing.RegisterRoute("registerpage", typeof(RegisterPage));

            // Табы
            Routing.RegisterRoute("matches", typeof(MatchesPage));
            Routing.RegisterRoute("chatslist", typeof(ChatsListPage));
            Routing.RegisterRoute("search", typeof(SearchPage));
            Routing.RegisterRoute("profileview", typeof(ProfileViewPage));
            Routing.RegisterRoute("profileedit", typeof(ProfileEditPage));

            // Модальные страницы
            Routing.RegisterRoute("userprofile", typeof(UserProfilePage));
            Routing.RegisterRoute("chat", typeof(ChatPage));

            // Защищённые страницы
            Routing.RegisterRoute("moderatorpanel", typeof(ModeratorPanelPage));
            Routing.RegisterRoute("adminpanel", typeof(AdminPanelPage));
        }
        
        public void ShowMainTabs(bool show)
        {
            Debug.WriteLine($"SHOW IS {show}");
            if (chatslistShell != null) chatslistShell.IsVisible = show;
            if (searchShell != null) searchShell.IsVisible = show;
            if (mainPageShell != null) mainPageShell.IsVisible = show;
            if (profileviewShell != null) profileviewShell.IsVisible = show;
            if (matchesShell != null) matchesShell.IsVisible = show;
        }


        private async void OnNavigating(object sender, ShellNavigatingEventArgs e)
        {
            int userId = Preferences.Default.Get("CurrentUserId", -1);
            var target = e.Target.Location.OriginalString;
            string userRole = Preferences.Default.Get("userRole", "User");

            if (target.Contains("///loginpage") || target.Contains("registerpage"))
            {

                logintab.IsVisible = true;
                ShowMainTabs(false);
                return;
            }
            logintab.IsVisible = false;
            ShowMainTabs(true);
            
            if (userId == -1)
            {
                e.Cancel();
                await Shell.Current.GoToAsync("///loginpage");
                return;
            }

            if (userRole == "Moderator") moderatorShell.IsVisible = true;
            else moderatorShell.IsVisible = false;
            Debug.WriteLine($"РОЛЬ: {userRole}");
            if (userRole == "Admin") adminShell.IsVisible = true;
            else adminShell.IsVisible = false;

            if (target.Contains("adminpanel"))
            {

                if (userRole != "Admin")
                {
                    e.Cancel();
                    await Application.Current.MainPage.DisplayAlert(
                        "Запрещено",
                        "Только администраторы могут открыть эту страницу!",
                        "OK");
                    return;
                }
            }

            if (target.Contains("moderatorpanel"))
            {
                
                if (userRole != "Moderator" && userRole != "Admin")
                {
                    e.Cancel();
                    await Application.Current.MainPage.DisplayAlert(
                        "Запрещено",
                        "Только модераторы могут открыть эту страницу!",
                        "OK");
                    return;
                }
            }
        }
    }
}
