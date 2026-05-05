using System.Text;
using System.Text.Json;
using System.Net.Http.Json;
using System.Xml.Serialization;
using WeatherApi.Marine.XML;

namespace Weather
{
    internal class QueryWeather
    {
        private readonly string key = "928fa897a1f0460caff213857250511";
        private readonly string city = "Volgograd";
        private readonly int days = 2;

        private readonly HttpClient weatherAPI = new()
        {
            BaseAddress = new Uri("https://api.weatherapi.com/v1/")
        };

        public async Task<Root?> QueryMarineWeatherXML()
        {
            try
            {
                string query = $"marine.xml?key={key}&q={city}&days={days}";

                HttpResponseMessage response = await weatherAPI.GetAsync(query);
                response.EnsureSuccessStatusCode();

                if (response.Content.Headers.ContentType?.MediaType != "text/xml")
                    return null;

                Stream xmlStream = await response.Content.ReadAsStreamAsync();
                XmlSerializer xmlSerializer = new(typeof(Root));

                return (Root?)xmlSerializer.Deserialize(xmlStream);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при запросе: {ex.Message}");
                return null;
            }
        }
    }
}