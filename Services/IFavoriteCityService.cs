using PrevisaoDoTempo.Models;

namespace PrevisaoDoTempo.Services;

public interface IFavoriteCityService
{
    bool HasFavoriteCity { get; }
    CityLocation? GetFavoriteCity();
    void SaveFavoriteCity(CityLocation city);
    void ClearFavoriteCity();
}
