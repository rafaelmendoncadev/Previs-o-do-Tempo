using System.Net;
using System.Text.Json;
using PrevisaoDoTempo.Models;

namespace PrevisaoDoTempo.Services;

public class OpenMeteoGeocodingService(HttpClient httpClient) : IGeocodingService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<IReadOnlyList<CityLocation>> SearchCitiesAsync(string query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
            return [];

        var encodedQuery = Uri.EscapeDataString(query.Trim());
        var url = $"https://geocoding-api.open-meteo.com/v1/search?name={encodedQuery}&count=10&language=pt&format=json";

        using var response = await httpClient.GetAsync(url, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return [];

        response.EnsureSuccessStatusCode();

        var content = await response.Content.ReadAsStreamAsync(cancellationToken);
        var geocoding = await JsonSerializer.DeserializeAsync<GeocodingResponse>(content, JsonOptions, cancellationToken);

        if (geocoding?.Results is null)
            return [];

        return geocoding.Results
            .Select(result => new CityLocation
            {
                Name = result.Name,
                Country = result.Country,
                Latitude = result.Latitude,
                Longitude = result.Longitude
            })
            .ToList();
    }
}
