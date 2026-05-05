using Weather;
using WeatherApi.Marine.XML;

class Program
{
    static async Task Main(string[] args)
    {
        QueryWeather proxy = new QueryWeather();

        Console.WriteLine("Получение морских данных...");
        Root? marineData = await proxy.QueryMarineWeatherXML();

        if (marineData != null)
        {
            DisplayMarineData(marineData);
        }
        else
        {
            Console.WriteLine("Ошибка получения данных");
        }
    }

    static void DisplayMarineData(Root marineData)
    {
        Console.WriteLine($"\n=== Морская погода для {marineData.Location?.Name} ===");
        Console.WriteLine($"Регион: {marineData.Location?.Region}, {marineData.Location?.Country}");
        Console.WriteLine($"Координаты: {marineData.Location?.Lat}, {marineData.Location?.Lon}");
        Console.WriteLine($"Локальное время: {marineData.Location?.Localtime}");
        Console.WriteLine();

        if (marineData.Forecast?.Forecastday != null)
        {
            foreach (var forecastDay in marineData.Forecast.Forecastday)
            {
                Console.WriteLine($"Дата: {forecastDay.Date}");
                Console.WriteLine($"Температура воды: {forecastDay.Day?.AvgTempC}°C");
                Console.WriteLine($"Состояние: {forecastDay.Day?.Condition?.Text}");
                Console.WriteLine($"Скорость ветра: {forecastDay.Day?.MaxWindKph} км/ч");
                Console.WriteLine($"Влажность: {forecastDay.Day?.AvgHumidity}%");
                Console.WriteLine($"Видимость: {forecastDay.Day?.AvgVisKm} км");

                // Информация о приливах
                if (forecastDay.Day?.Tides?.TideList != null)
                {
                    Console.WriteLine("Приливы:");
                    foreach (var tide in forecastDay.Day.Tides.TideList)
                    {
                        Console.WriteLine($"  {tide.TideTime} - {tide.TideType}: {tide.TideHeightMt} м");
                    }
                }

                // Астрономическая информация
                if (forecastDay.Astro != null)
                {
                    Console.WriteLine($"Восход: {forecastDay.Astro.Sunrise}");
                    Console.WriteLine($"Закат: {forecastDay.Astro.Sunset}");
                }

                Console.WriteLine("--- Почасовые данные ---");
                if (forecastDay.Hour != null)
                {
                    foreach (var hour in forecastDay.Hour) // Показываем только первые 4 часа для краткости
                    {
                        Console.WriteLine($"  {hour.Time}: {hour.TempC}°C, ветер {hour.WindKph} км/ч, волны {hour.SigHtMt} м");
                    }
                    
                }

                Console.WriteLine(new string('=', 50));
            }
        }
    }
}