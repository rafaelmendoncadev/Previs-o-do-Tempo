using System.Globalization;
using System.Text.Json;
using PrevisaoDoTempo.Models;

namespace PrevisaoDoTempo.Services;

public class OpenMeteoWeatherService(HttpClient httpClient) : IWeatherService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<WeatherData> GetWeatherAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
    {
        var url =
            "https://api.open-meteo.com/v1/forecast?" +
            $"latitude={latitude.ToString(CultureInfo.InvariantCulture)}&" +
            $"longitude={longitude.ToString(CultureInfo.InvariantCulture)}&" +
            "current=temperature_2m,relative_humidity_2m,apparent_temperature,weather_code,wind_speed_10m&" +
            "hourly=temperature_2m,precipitation_probability,precipitation&" +
            "daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max,precipitation_sum&" +
            "timezone=auto&forecast_days=7";

        using var response = await httpClient.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStreamAsync(cancellationToken);
        var forecast = await JsonSerializer.DeserializeAsync<ForecastResponse>(content, JsonOptions, cancellationToken)
            ?? throw new InvalidOperationException("Resposta de clima inválida.");

        if (forecast.Current is null || forecast.Hourly is null || forecast.Daily is null)
            throw new InvalidOperationException("Dados de clima incompletos.");

        var current = new CurrentWeather
        {
            Temperature = forecast.Current.Temperature2m,
            ApparentTemperature = forecast.Current.ApparentTemperature,
            Humidity = forecast.Current.RelativeHumidity2m,
            WindSpeed = forecast.Current.WindSpeed10m,
            WeatherCode = forecast.Current.WeatherCode
        };

        var hourly = new List<HourlyForecast>();
        var hourlyCount = Math.Min(
            forecast.Hourly.Time.Count,
            Math.Min(forecast.Hourly.Temperature2m.Count, forecast.Hourly.PrecipitationProbability.Count));

        for (var i = 0; i < hourlyCount; i++)
        {
            if (!DateTime.TryParse(forecast.Hourly.Time[i], out var time))
                continue;

            hourly.Add(new HourlyForecast
            {
                Time = time,
                Temperature = forecast.Hourly.Temperature2m[i],
                PrecipitationProbability = forecast.Hourly.PrecipitationProbability[i],
                Precipitation = i < forecast.Hourly.Precipitation.Count
                    ? forecast.Hourly.Precipitation[i]
                    : 0
            });
        }

        var daily = new List<DailyForecast>();
        var dailyCount = Math.Min(
            forecast.Daily.Time.Count,
            Math.Min(forecast.Daily.WeatherCode.Count, forecast.Daily.Temperature2mMax.Count));

        for (var i = 0; i < dailyCount; i++)
        {
            if (!DateOnly.TryParse(forecast.Daily.Time[i], out var date))
                continue;

            daily.Add(new DailyForecast
            {
                Date = date,
                TemperatureMax = forecast.Daily.Temperature2mMax[i],
                TemperatureMin = forecast.Daily.Temperature2mMin[i],
                WeatherCode = forecast.Daily.WeatherCode[i],
                PrecipitationProbabilityMax = i < forecast.Daily.PrecipitationProbabilityMax.Count
                    ? forecast.Daily.PrecipitationProbabilityMax[i]
                    : 0,
                PrecipitationSum = i < forecast.Daily.PrecipitationSum.Count
                    ? forecast.Daily.PrecipitationSum[i]
                    : 0
            });
        }

        return new WeatherData
        {
            Current = current,
            Hourly = hourly,
            Daily = daily
        };
    }
}
