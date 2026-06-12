using PrevisaoDoTempo.Models;

namespace PrevisaoDoTempo.Services;

public interface IGeocodingService
{
    Task<IReadOnlyList<CityLocation>> SearchCitiesAsync(string query, CancellationToken cancellationToken = default);
}
