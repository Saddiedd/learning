using DBapp.Models;
using DBapp.ViewModels;
using DBapp.Services;

namespace DBapp.Views
{
    public partial class EditPerformancePage : ContentPage
    {
        public EditPerformancePage(PerformanceManagementService managementService)
        {
            InitializeComponent();

            // Устанавливаем BindingContext с зависимостями
            BindingContext = new EditPerformanceViewModel(managementService);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            // Получаем переданное представление и инициализируем ViewModel
            if (BindingContext is EditPerformanceViewModel viewModel)
            {
                var performance = GetPerformanceFromParameters();
                if (performance != null)
                {
                    viewModel.Initialize(performance);
                }
            }
        }

        private Performance GetPerformanceFromParameters()
        {
            if (Shell.Current?.CurrentState?.Location is not null)
            {
                var segments = Shell.Current.CurrentState.Location.OriginalString.Split('/');
                // Логика получения параметров из навигации
            }

            // Альтернативный способ: через Query Parameters
            if (Shell.Current?.CurrentState?.Location?.Query != null)
            {
                // Разбор query parameters
            }

            return null;
        }
    }
}