using DBapp.Services;

namespace DBapp.Views
{
    public partial class AddPerformancePage : ContentPage
    {
        private readonly PerformanceManagementService _managementService;

        public AddPerformancePage(PerformanceManagementService managementService)
        {
            InitializeComponent();
            _managementService = managementService;

            // Устанавливаем значения по умолчанию
            SetDefaultValues();

            // Назначаем обработчики событий
            SaveButton.Clicked += OnSaveClicked;
            CancelButton.Clicked += OnCancelClicked;
        }

        private void SetDefaultValues()
        {
            // Устанавливаем дату на 7 дней вперед
            DatePicker.Date = DateTime.Now.AddDays(7);
            TimePicker.Time = new TimeSpan(19, 0, 0);
            DurationEntry.Text = "120";
            PriceEntry.Text = "1500";
            SeatsEntry.Text = "100";
            GenrePicker.SelectedIndex = 0;
        }

        private async void OnSaveClicked(object sender, EventArgs e)
        {
            if (!ValidateForm())
                return;

            try
            {
                // Показываем индикатор загрузки
                IsBusy(true);

                // Собираем данные
                var performanceDate = DatePicker.Date + TimePicker.Time;

                var (success, message, performanceId) = await _managementService.AddPerformanceAsync(
                    TitleEntry.Text.Trim(),
                    DescriptionEditor.Text.Trim(),
                    GenrePicker.SelectedItem?.ToString(),
                    int.Parse(DurationEntry.Text),
                    performanceDate,
                    decimal.Parse(PriceEntry.Text),
                    int.Parse(SeatsEntry.Text),
                    string.IsNullOrWhiteSpace(ImageUrlEntry.Text) ? null : ImageUrlEntry.Text.Trim()
                );

                if (success)
                {
                    await DisplayAlert("Успех", message, "OK");
                    await Shell.Current.GoToAsync("..");
                }
                else
                {
                    ShowError(message);
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка при сохранении: {ex.Message}");
            }
            finally
            {
                IsBusy(false);
            }
        }

        private async void OnCancelClicked(object sender, EventArgs e)
        {
            bool confirm = await DisplayAlert("Отмена",
                "Вы уверены, что хотите отменить создание представления?",
                "Да, отменить", "Продолжить");

            if (confirm)
            {
                await Shell.Current.GoToAsync("..");
            }
        }

        private bool ValidateForm()
        {
            ErrorLabel.IsVisible = false;

            if (string.IsNullOrWhiteSpace(TitleEntry.Text))
            {
                ShowError("Введите название спектакля");
                return false;
            }

            if (GenrePicker.SelectedIndex == -1)
            {
                ShowError("Выберите жанр");
                return false;
            }

            if (!int.TryParse(DurationEntry.Text, out int duration) || duration <= 0)
            {
                ShowError("Введите корректную длительность");
                return false;
            }

            if (!decimal.TryParse(PriceEntry.Text, out decimal price) || price <= 0)
            {
                ShowError("Введите корректную цену");
                return false;
            }

            if (!int.TryParse(SeatsEntry.Text, out int seats) || seats <= 0)
            {
                ShowError("Введите корректное количество мест");
                return false;
            }

            var performanceDate = DatePicker.Date + TimePicker.Time;
            if (performanceDate <= DateTime.Now)
            {
                ShowError("Дата представления должна быть в будущем");
                return false;
            }

            return true;
        }

        private void ShowError(string message)
        {
            ErrorLabel.Text = message;
            ErrorLabel.IsVisible = true;
        }

        private void IsBusy(bool busy)
        {
            // Блокируем форму во время сохранения
            TitleEntry.IsEnabled = !busy;
            GenrePicker.IsEnabled = !busy;
            DescriptionEditor.IsEnabled = !busy;
            DatePicker.IsEnabled = !busy;
            TimePicker.IsEnabled = !busy;
            DurationEntry.IsEnabled = !busy;
            PriceEntry.IsEnabled = !busy;
            SeatsEntry.IsEnabled = !busy;
            ImageUrlEntry.IsEnabled = !busy;
            SaveButton.IsEnabled = !busy;
            CancelButton.IsEnabled = !busy;
        }
    }
}