using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using PrevisaoDoTempo.Models;
using PrevisaoDoTempo.Services;
using SkiaSharp;

namespace PrevisaoDoTempo.ViewModels;

public partial class WeatherViewModel : ObservableObject
{
    private readonly IGeocodingService _geocodingService;
    private readonly IWeatherService _weatherService;
    private readonly IFavoriteCityService _favoriteCityService;
    private readonly List<HourlyForecast> _hourlyForecasts = [];
    private bool _initialized;

    private static readonly SKColor PrimaryColor = SKColor.Parse("#0284C7");
    private static readonly SKColor PrimaryLightColor = SKColor.Parse("#38BDF8");
    private static readonly SKColor PrimaryDarkColor = SKColor.Parse("#0369A1");
    private static readonly SKColor TextMutedColor = SKColor.Parse("#94A3B8");

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private CityLocation? _selectedCity;

    [ObservableProperty]
    private CityLocation? _favoriteCity;

    [ObservableProperty]
    private CurrentWeather? _currentWeather;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private ForecastPeriod _selectedPeriod = ForecastPeriod.Hours24;

    [ObservableProperty]
    private ISeries[] _temperatureSeries = [];

    [ObservableProperty]
    private ISeries[] _rainSeries = [];

    [ObservableProperty]
    private Axis[] _temperatureXAxes = [new Axis { Labels = Array.Empty<string>() }];

    [ObservableProperty]
    private Axis[] _rainXAxes = [new Axis { Labels = Array.Empty<string>() }];

    public ObservableCollection<CityLocation> CitySuggestions { get; } = [];
    public ObservableCollection<DailyForecast> DailyForecasts { get; } = [];

    public bool HasWeather => CurrentWeather is not null;
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool HasSuggestions => CitySuggestions.Count > 0;
    public bool HasFavoriteCity => FavoriteCity is not null;
    public bool IsShowingFavoriteCity =>
        SelectedCity is not null &&
        FavoriteCity is not null &&
        SelectedCity.Latitude == FavoriteCity.Latitude &&
        SelectedCity.Longitude == FavoriteCity.Longitude &&
        SelectedCity.Name == FavoriteCity.Name;
    public bool CanSaveFavoriteCity => SelectedCity is not null && !IsShowingFavoriteCity;
    public bool ShowNoResults => !IsLoading && !HasSuggestions && !string.IsNullOrWhiteSpace(SearchText) && SelectedCity is null;
    public bool ShowOnboarding => !HasFavoriteCity;
    public bool ShowCharts => HasWeather && TemperatureSeries.Length > 0;
    public bool IsPeriod24Selected => SelectedPeriod == ForecastPeriod.Hours24;
    public bool IsPeriod48Selected => SelectedPeriod == ForecastPeriod.Hours48;
    public bool IsPeriod7Selected => SelectedPeriod == ForecastPeriod.Days7;

    public WeatherViewModel(
        IGeocodingService geocodingService,
        IWeatherService weatherService,
        IFavoriteCityService favoriteCityService)
    {
        _geocodingService = geocodingService;
        _weatherService = weatherService;
        _favoriteCityService = favoriteCityService;
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        if (_initialized)
            return;

        _initialized = true;
        FavoriteCity = _favoriteCityService.GetFavoriteCity();
        NotifyStateProperties();

        if (FavoriteCity is not null)
        {
            SelectedCity = FavoriteCity;
            SearchText = FavoriteCity.DisplayName;
            await LoadWeatherAsync();
        }
    }

    [RelayCommand]
    private async Task SearchCitiesAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchText))
        {
            ClearSuggestions();
            return;
        }

        IsLoading = true;
        ErrorMessage = null;

        try
        {
            var cities = await _geocodingService.SearchCitiesAsync(SearchText);

            CitySuggestions.Clear();
            foreach (var city in cities)
                CitySuggestions.Add(city);

            if (cities.Count == 0)
                ErrorMessage = "Nenhuma cidade encontrada. Tente outro nome.";
        }
        catch (HttpRequestException)
        {
            ErrorMessage = "Erro de conexão. Verifique sua internet e tente novamente.";
            ClearSuggestions();
        }
        catch (Exception)
        {
            ErrorMessage = "Não foi possível buscar cidades. Tente novamente.";
            ClearSuggestions();
        }
        finally
        {
            IsLoading = false;
            NotifyStateProperties();
        }
    }

    [RelayCommand]
    private async Task SelectCityAsync(CityLocation city)
    {
        SelectedCity = city;
        SearchText = city.DisplayName;
        CitySuggestions.Clear();
        await LoadWeatherAsync();
    }

    [RelayCommand]
    private async Task RefreshWeatherAsync()
    {
        if (SelectedCity is null)
        {
            ErrorMessage = "Selecione uma cidade para atualizar a previsão.";
            NotifyStateProperties();
            return;
        }

        await LoadWeatherAsync();
    }

    [RelayCommand]
    private void SetFavoriteCity()
    {
        if (SelectedCity is null)
            return;

        _favoriteCityService.SaveFavoriteCity(SelectedCity);
        FavoriteCity = SelectedCity;
        NotifyStateProperties();
    }

    [RelayCommand]
    private void ChangePeriod(ForecastPeriod period)
    {
        SelectedPeriod = period;
        UpdateChartSeries();
        NotifyStateProperties();
    }

    private async Task LoadWeatherAsync()
    {
        if (SelectedCity is null)
            return;

        IsLoading = true;
        ErrorMessage = null;
        CurrentWeather = null;
        DailyForecasts.Clear();
        _hourlyForecasts.Clear();
        TemperatureSeries = [];
        RainSeries = [];
        NotifyStateProperties();

        try
        {
            var weather = await _weatherService.GetWeatherAsync(
                SelectedCity.Latitude,
                SelectedCity.Longitude);

            CurrentWeather = weather.Current;
            _hourlyForecasts.AddRange(weather.Hourly);

            foreach (var day in weather.Daily)
                DailyForecasts.Add(day);

            UpdateChartSeries();
        }
        catch (HttpRequestException)
        {
            ErrorMessage = "Erro de conexão. Verifique sua internet e tente novamente.";
        }
        catch (Exception)
        {
            ErrorMessage = "Não foi possível carregar a previsão do tempo.";
        }
        finally
        {
            IsLoading = false;
            NotifyStateProperties();
        }
    }

    private void UpdateChartSeries()
    {
        if (!HasWeather)
            return;

        if (SelectedPeriod == ForecastPeriod.Days7)
            BuildDailyChartSeries();
        else
            BuildHourlyChartSeries(SelectedPeriod == ForecastPeriod.Hours48 ? 48 : 24);

        NotifyStateProperties();
    }

    private void BuildHourlyChartSeries(int hours)
    {
        var startTime = _hourlyForecasts.Count > 0
            ? _hourlyForecasts[0].Time
            : DateTime.Now;

        var filtered = _hourlyForecasts
            .Where(h => h.Time >= startTime && h.Time < startTime.AddHours(hours))
            .ToList();

        if (filtered.Count == 0)
        {
            TemperatureSeries = [];
            RainSeries = [];
            return;
        }

        var labels = filtered.Select(h => h.HourLabel).ToArray();
        var labelStep = hours <= 24 ? 3 : 6;

        TemperatureSeries =
        [
            new LineSeries<double>
            {
                Name = "Temperatura",
                Values = filtered.Select(h => h.Temperature).ToArray(),
                Stroke = new SolidColorPaint(PrimaryColor) { StrokeThickness = 3 },
                Fill = new SolidColorPaint(PrimaryColor.WithAlpha(40)),
                GeometryFill = new SolidColorPaint(PrimaryColor),
                GeometryStroke = new SolidColorPaint(PrimaryColor) { StrokeThickness = 2 },
                GeometrySize = 6
            }
        ];

        RainSeries =
        [
            new ColumnSeries<int>
            {
                Name = "Chuva (%)",
                Values = filtered.Select(h => h.PrecipitationProbability).ToArray(),
                Fill = new SolidColorPaint(PrimaryLightColor),
                MaxBarWidth = 16
            }
        ];

        TemperatureXAxes = [CreateCategoryAxis(labels, labelStep)];
        RainXAxes = [CreateCategoryAxis(labels, labelStep)];
    }

    private void BuildDailyChartSeries()
    {
        var days = DailyForecasts.ToList();
        if (days.Count == 0)
        {
            TemperatureSeries = [];
            RainSeries = [];
            return;
        }

        var labels = days.Select(d => d.DayName).ToArray();

        TemperatureSeries =
        [
            new LineSeries<double>
            {
                Name = "Máxima",
                Values = days.Select(d => d.TemperatureMax).ToArray(),
                Stroke = new SolidColorPaint(PrimaryColor) { StrokeThickness = 3 },
                GeometryFill = new SolidColorPaint(PrimaryColor),
                GeometryStroke = new SolidColorPaint(PrimaryColor) { StrokeThickness = 2 },
                GeometrySize = 6
            },
            new LineSeries<double>
            {
                Name = "Mínima",
                Values = days.Select(d => d.TemperatureMin).ToArray(),
                Stroke = new SolidColorPaint(PrimaryLightColor) { StrokeThickness = 3 },
                GeometryFill = new SolidColorPaint(PrimaryLightColor),
                GeometryStroke = new SolidColorPaint(PrimaryLightColor) { StrokeThickness = 2 },
                GeometrySize = 6
            }
        ];

        RainSeries =
        [
            new ColumnSeries<int>
            {
                Name = "Chuva (%)",
                Values = days.Select(d => d.PrecipitationProbabilityMax).ToArray(),
                Fill = new SolidColorPaint(PrimaryDarkColor.WithAlpha(180)),
                MaxBarWidth = 24
            }
        ];

        TemperatureXAxes = [CreateCategoryAxis(labels, 1)];
        RainXAxes = [CreateCategoryAxis(labels, 1)];
    }

    private static Axis CreateCategoryAxis(string[] labels, int labelStep)
    {
        return new Axis
        {
            Labels = labels,
            LabelsRotation = 0,
            TextSize = 11,
            LabelsPaint = new SolidColorPaint(TextMutedColor),
            SeparatorsPaint = new SolidColorPaint(SKColor.Parse("#E2E8F0")) { StrokeThickness = 1 },
            MinStep = labelStep
        };
    }

    private void ClearSuggestions()
    {
        CitySuggestions.Clear();
        NotifyStateProperties();
    }

    private void NotifyStateProperties()
    {
        OnPropertyChanged(nameof(HasWeather));
        OnPropertyChanged(nameof(HasError));
        OnPropertyChanged(nameof(HasSuggestions));
        OnPropertyChanged(nameof(HasFavoriteCity));
        OnPropertyChanged(nameof(IsShowingFavoriteCity));
        OnPropertyChanged(nameof(CanSaveFavoriteCity));
        OnPropertyChanged(nameof(ShowNoResults));
        OnPropertyChanged(nameof(ShowOnboarding));
        OnPropertyChanged(nameof(ShowCharts));
        OnPropertyChanged(nameof(IsPeriod24Selected));
        OnPropertyChanged(nameof(IsPeriod48Selected));
        OnPropertyChanged(nameof(IsPeriod7Selected));
    }

    partial void OnSearchTextChanged(string value)
    {
        if (SelectedCity is not null && value != SelectedCity.DisplayName)
            SelectedCity = null;

        NotifyStateProperties();
    }

    partial void OnErrorMessageChanged(string? value) => NotifyStateProperties();
    partial void OnCurrentWeatherChanged(CurrentWeather? value) => NotifyStateProperties();
    partial void OnIsLoadingChanged(bool value) => NotifyStateProperties();
    partial void OnFavoriteCityChanged(CityLocation? value) => NotifyStateProperties();
    partial void OnSelectedCityChanged(CityLocation? value) => NotifyStateProperties();
    partial void OnSelectedPeriodChanged(ForecastPeriod value) => NotifyStateProperties();
}
