using Meetings.Services;
using Meetings.Services.Interfaces;
using Meetings.ViewModels;
using Meetings.Views;
using Microsoft.Extensions.Logging;


namespace Meetings
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if DEBUG
            builder.Logging.AddDebug();
#endif

            // SERVICES 
            builder.Services.AddSingleton<IDatabaseService, DatabaseService>();
            builder.Services.AddSingleton<IAuthService, AuthService>();
            builder.Services.AddSingleton<IRecommendationService, RecommendationService>();
            builder.Services.AddSingleton<ISearchService, SearchService>();

            // IEWMODELS
            builder.Services.AddTransient<LoginViewModel>();
            builder.Services.AddTransient<RegisterViewModel>();
            builder.Services.AddTransient<ProfileViewViewModel>();
            builder.Services.AddTransient<ProfileEditViewModel>();
            builder.Services.AddTransient<MainPageViewModel>();
            builder.Services.AddTransient<ChatViewModel>();
            builder.Services.AddTransient<SearchViewModel>();
            builder.Services.AddTransient<MatchesViewModel>();
            builder.Services.AddTransient<ModeratorPanelViewModel>();
            builder.Services.AddTransient<AdminPanelViewModel>();
            builder.Services.AddTransient<ChatsListViewModel>();
            builder.Services.AddTransient<UserProfileViewModel>();

            // PAGES 
            builder.Services.AddTransient<LoginPage>();
            builder.Services.AddTransient<RegisterPage>();
            builder.Services.AddTransient<ProfileEditPage>();
            builder.Services.AddTransient<ProfileViewPage>();
            builder.Services.AddTransient<MainPage>();
            builder.Services.AddTransient<UserProfilePage>();
            builder.Services.AddTransient<ChatPage>();
            builder.Services.AddTransient<SearchPage>();
            builder.Services.AddTransient<MatchesPage>();
            builder.Services.AddTransient<ModeratorPanelPage>();
            builder.Services.AddTransient<AdminPanelPage>();
            builder.Services.AddTransient<ChatsListPage>();

            return builder.Build();
        }
    }
}