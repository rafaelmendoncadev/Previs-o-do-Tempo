using PrevisaoDoTempo.Models;

namespace PrevisaoDoTempo.Services;

public interface IWeatherService
{
    Task<WeatherData> GetWeatherAsync(double latitude, double longitude, CancellationToken cancellationToken = default);
}
