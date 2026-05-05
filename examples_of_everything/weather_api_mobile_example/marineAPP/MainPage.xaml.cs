using Weather;

namespace marineAPP
{
    public partial class MainPage : ContentPage
    {
        private QueryWeather weatherService;

        public MainPage()
        {
            InitializeComponent();
            weatherService = new QueryWeather();
        }

        private async void OnGetWeatherClicked(object sender, EventArgs e)
        {
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;
            WeatherFrame.IsVisible = false;
            ErrorLabel.IsVisible = false;

            try
            {
                string city = CityEntry.Text?.Trim();
                if (string.IsNullOrWhiteSpace(city))
                {
                    ShowError("Введите название города");
                    return;
                }

                // Получаем выбранное количество дней
                int days = DaysPicker.SelectedIndex + 1;

                var marineData = await weatherService.QueryMarineWeatherXML(city, days);

                if (marineData != null)
                {
                    DisplayWeatherData(marineData);
                }
                else
                {
                    ShowError("Не удалось получить данные");
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка: {ex.Message}");
            }
            finally
            {
                LoadingIndicator.IsVisible = false;
                LoadingIndicator.IsRunning = false;
            }
        }

        private void DisplayWeatherData(WeatherApi.Marine.XML.Root marineData)
        {
            WeatherFrame.IsVisible = true;
            LocationLabel.Text = $"📍 {marineData.Location?.Name}, {marineData.Location?.Country}";

            string weatherInfo = "";

            if (marineData.Forecast?.Forecastday != null)
            {
                foreach (var forecastDay in marineData.Forecast.Forecastday)
                {
                    weatherInfo += $"{forecastDay.Date}\n";
                    weatherInfo += $"Вода: {forecastDay.Day?.AvgTempC}°C\n";
                    weatherInfo += $"Ветер: {forecastDay.Day?.MaxWindKph} км/ч\n";
                    weatherInfo += $"Влажность: {forecastDay.Day?.AvgHumidity}%\n";
                    weatherInfo += $"Видимость: {forecastDay.Day?.AvgVisKm} км\n";
                    weatherInfo += $"Состояние: {forecastDay.Day?.Condition?.Text}\n";

                    // Приливы
                    if (forecastDay.Day?.Tides?.TideList != null && forecastDay.Day.Tides.TideList.Count > 0)
                    {
                        weatherInfo += $"Приливы:\n";
                        foreach (var tide in forecastDay.Day.Tides.TideList)
                        {
                            weatherInfo += $"   {tide.TideTime} - {tide.TideType}: {tide.TideHeightMt:F1} м\n";
                        }
                    }

                    // Астрономия
                    if (forecastDay.Astro != null)
                    {
                        weatherInfo += $"Восход: {forecastDay.Astro.Sunrise}\n";
                        weatherInfo += $"Закат: {forecastDay.Astro.Sunset}\n";
                    }

                    weatherInfo += "\n────────────────────\n\n";
                }
            }

            WeatherLabel.Text = weatherInfo;
        }

        private void ShowError(string message)
        {
            ErrorLabel.Text = message;
            ErrorLabel.IsVisible = true;
        }
    }
}