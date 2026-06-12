namespace PrevisaoDoTempo.Models;

public class CityLocation
{
    public required string Name { get; init; }
    public required string Country { get; init; }
    public double Latitude { get; init; }
    public double Longitude { get; init; }

    public string DisplayName => string.IsNullOrWhiteSpace(Country)
        ? Name
        : $"{Name}, {Country}";
}
