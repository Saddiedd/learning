
using DBapp.ViewModels;
using DBapp.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DBapp.Views
{
    public partial class PerformancesPage : ContentPage
    {
        public PerformancesPage()
        {
            InitializeComponent();

            // Устанавливаем BindingContext через DI
            SetBindingContext();
        }

        private void SetBindingContext()
        {
            try
            {
                var viewModel = Handler.MauiContext.Services.GetService<PerformancesViewModel>();
                if (viewModel != null)
                {
                    BindingContext = viewModel;
                }
                else
                {
                    // Fallback
                    var databaseService = new DatabaseService();
                    var authService = new AuthService(databaseService);
                    var managementService = new PerformanceManagementService(databaseService);
                    BindingContext = new PerformancesViewModel(databaseService, authService, managementService);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error setting PerformancesPage BindingContext: {ex.Message}");
            }
        }
    }
}
