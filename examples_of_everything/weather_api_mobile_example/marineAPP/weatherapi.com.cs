using System.Xml.Serialization;

namespace WeatherApi.Marine.XML
{
    [XmlRoot(ElementName = "condition")]
    public class Condition
    {
        [XmlElement(ElementName = "text")]
        public string? Text { get; set; }

        [XmlElement(ElementName = "icon")]
        public string? Icon { get; set; }

        [XmlElement(ElementName = "code")]
        public int Code { get; set; }
    }

    [XmlRoot(ElementName = "tide")]
    public class Tide
    {
        [XmlElement(ElementName = "tide_time")]
        public string? TideTime { get; set; }

        [XmlElement(ElementName = "tide_height_mt")]
        public double TideHeightMt { get; set; }

        [XmlElement(ElementName = "tide_type")]
        public string? TideType { get; set; }
    }

    [XmlRoot(ElementName = "tides")]
    public class Tides
    {
        [XmlElement(ElementName = "tide")]
        public List<Tide>? TideList { get; set; }
    }

    [XmlRoot(ElementName = "day")]
    public class Day
    {
        [XmlElement(ElementName = "maxtemp_c")]
        public double MaxTempC { get; set; }

        [XmlElement(ElementName = "mintemp_c")]
        public double MinTempC { get; set; }

        [XmlElement(ElementName = "avgtemp_c")]
        public double AvgTempC { get; set; }

        [XmlElement(ElementName = "maxwind_kph")]
        public double MaxWindKph { get; set; }

        [XmlElement(ElementName = "totalprecip_mm")]
        public double TotalPrecipMm { get; set; }

        [XmlElement(ElementName = "avgvis_km")]
        public double AvgVisKm { get; set; }

        [XmlElement(ElementName = "avghumidity")]
        public double AvgHumidity { get; set; }

        [XmlElement(ElementName = "tides")]
        public Tides? Tides { get; set; }

        [XmlElement(ElementName = "condition")]
        public Condition? Condition { get; set; }

        [XmlElement(ElementName = "uv")]
        public double UV { get; set; }
    }

    [XmlRoot(ElementName = "astro")]
    public class Astro
    {
        [XmlElement(ElementName = "sunrise")]
        public string? Sunrise { get; set; }

        [XmlElement(ElementName = "sunset")]
        public string? Sunset { get; set; }

        [XmlElement(ElementName = "moonrise")]
        public string? Moonrise { get; set; }

        [XmlElement(ElementName = "moonset")]
        public string? Moonset { get; set; }

        [XmlElement(ElementName = "moon_phase")]
        public string? MoonPhase { get; set; }

        [XmlElement(ElementName = "moon_illumination")]
        public int MoonIllumination { get; set; }
    }

    [XmlRoot(ElementName = "hour")]
    public class Hour
    {
        [XmlElement(ElementName = "time")]
        public string? Time { get; set; }

        [XmlElement(ElementName = "temp_c")]
        public double TempC { get; set; }

        [XmlElement(ElementName = "is_day")]
        public int IsDay { get; set; }

        [XmlElement(ElementName = "condition")]
        public Condition? Condition { get; set; }

        [XmlElement(ElementName = "wind_kph")]
        public double WindKph { get; set; }

        [XmlElement(ElementName = "wind_dir")]
        public string? WindDir { get; set; }

        [XmlElement(ElementName = "pressure_mb")]
        public double PressureMb { get; set; }

        [XmlElement(ElementName = "precip_mm")]
        public double PrecipMm { get; set; }

        [XmlElement(ElementName = "humidity")]
        public int Humidity { get; set; }

        [XmlElement(ElementName = "cloud")]
        public int Cloud { get; set; }

        [XmlElement(ElementName = "feelslike_c")]
        public double FeelsLikeC { get; set; }

        [XmlElement(ElementName = "vis_km")]
        public double VisKm { get; set; }

        [XmlElement(ElementName = "gust_kph")]
        public double GustKph { get; set; }

        [XmlElement(ElementName = "sig_ht_mt")]
        public double SigHtMt { get; set; }

        [XmlElement(ElementName = "swell_ht_mt")]
        public double SwellHtMt { get; set; }

        [XmlElement(ElementName = "swell_dir")]
        public string? SwellDir { get; set; }

        [XmlElement(ElementName = "swell_period_secs")]
        public double SwellPeriodSecs { get; set; }

        [XmlElement(ElementName = "water_temp_c")]
        public double WaterTempC { get; set; }
    }

    [XmlRoot(ElementName = "forecastday")]
    public class Forecastday
    {
        [XmlElement(ElementName = "date")]
        public string? Date { get; set; }

        [XmlElement(ElementName = "day")]
        public Day? Day { get; set; }

        [XmlElement(ElementName = "astro")]
        public Astro? Astro { get; set; }

        [XmlElement(ElementName = "hour")]
        public List<Hour>? Hour { get; set; }
    }

    [XmlRoot(ElementName = "forecast")]
    public class Forecast
    {
        [XmlElement(ElementName = "forecastday")]
        public List<Forecastday>? Forecastday { get; set; }
    }

    [XmlRoot(ElementName = "location")]
    public class Location
    {
        [XmlElement(ElementName = "name")]
        public string? Name { get; set; }

        [XmlElement(ElementName = "region")]
        public string? Region { get; set; }

        [XmlElement(ElementName = "country")]
        public string? Country { get; set; }

        [XmlElement(ElementName = "lat")]
        public double Lat { get; set; }

        [XmlElement(ElementName = "lon")]
        public double Lon { get; set; }

        [XmlElement(ElementName = "tz_id")]
        public string? TzId { get; set; }

        [XmlElement(ElementName = "localtime")]
        public string? Localtime { get; set; }
    }

    [XmlRoot(ElementName = "root")]
    public class Root
    {
        [XmlElement(ElementName = "location")]
        public Location? Location { get; set; }

        [XmlElement(ElementName = "forecast")]
        public Forecast? Forecast { get; set; }
    }
}