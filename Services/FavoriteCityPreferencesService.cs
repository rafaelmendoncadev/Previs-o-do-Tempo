using PrevisaoDoTempo.Models;

namespace PrevisaoDoTempo.Services;

public class FavoriteCityPreferencesService : IFavoriteCityService
{
    private const string NameKey = "favorite_city_name";
    private const string CountryKey = "favorite_city_country";
    private const string LatitudeKey = "favorite_city_latitude";
    private const string LongitudeKey = "favorite_city_longitude";

    public bool HasFavoriteCity => !string.IsNullOrWhiteSpace(Preferences.Get(NameKey, string.Empty));

    public CityLocation? GetFavoriteCity()
    {
        var name = Preferences.Get(NameKey, string.Empty);
        if (string.IsNullOrWhiteSpace(name))
            return null;

        return new CityLocation
        {
            Name = name,
            Country = Preferences.Get(CountryKey, string.Empty),
            Latitude = Preferences.Get(LatitudeKey, 0d),
            Longitude = Preferences.Get(LongitudeKey, 0d)
        };
    }

    public void SaveFavoriteCity(CityLocation city)
    {
        Preferences.Set(NameKey, city.Name);
        Preferences.Set(CountryKey, city.Country);
        Preferences.Set(LatitudeKey, city.Latitude);
        Preferences.Set(LongitudeKey, city.Longitude);
    }

    public void ClearFavoriteCity()
    {
        Preferences.Remove(NameKey);
        Preferences.Remove(CountryKey);
        Preferences.Remove(LatitudeKey);
        Preferences.Remove(LongitudeKey);
    }
}
