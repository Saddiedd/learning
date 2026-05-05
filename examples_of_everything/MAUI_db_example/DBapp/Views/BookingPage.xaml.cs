using DBapp.ViewModels;
using DBapp.Services;

namespace DBapp.Views
{
    public partial class BookingPage : ContentPage
    {
        public BookingPage(DatabaseService databaseService)
        {
            InitializeComponent();

            // ✅ Устанавливаем BindingContext в code-behind
            BindingContext = new BookingViewModel(databaseService);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            // Загружаем места когда страница появляется
            if (BindingContext is BookingViewModel viewModel)
            {
                viewModel.LoadSeatsCommand?.Execute(null);
            }
        }
    }
}