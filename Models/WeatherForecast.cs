namespace PrevisaoDoTempo.Models;

public enum ForecastPeriod
{
    Hours24,
    Hours48,
    Days7
}

public class CurrentWeather
{
    public double Temperature { get; init; }
    public double ApparentTemperature { get; init; }
    public int Humidity { get; init; }
    public double WindSpeed { get; init; }
    public int WeatherCode { get; init; }
    public string Description => WeatherCodeMapper.GetDescription(WeatherCode);
    public string Icon => WeatherCodeMapper.GetIcon(WeatherCode);
}

public class HourlyForecast
{
    public DateTime Time { get; init; }
    public double Temperature { get; init; }
    public int PrecipitationProbability { get; init; }
    public double Precipitation { get; init; }
    public string HourLabel => Time.ToString("HH:mm");
}

public class DailyForecast
{
    public required DateOnly Date { get; init; }
    public double TemperatureMax { get; init; }
    public double TemperatureMin { get; init; }
    public int WeatherCode { get; init; }
    public int PrecipitationProbabilityMax { get; init; }
    public double PrecipitationSum { get; init; }
    public string DayName => Date.ToString("ddd", new System.Globalization.CultureInfo("pt-BR"));
    public string Description => WeatherCodeMapper.GetDescription(WeatherCode);
    public string Icon => WeatherCodeMapper.GetIcon(WeatherCode);
}

public class WeatherData
{
    public required CurrentWeather Current { get; init; }
    public required IReadOnlyList<HourlyForecast> Hourly { get; init; }
    public required IReadOnlyList<DailyForecast> Daily { get; init; }
}
