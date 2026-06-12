using CommunityToolkit.Maui;
using LiveChartsCore.SkiaSharpView.Maui;
using Microsoft.Extensions.Logging;
using PrevisaoDoTempo.Services;
using PrevisaoDoTempo.ViewModels;
using PrevisaoDoTempo.Views;
using SkiaSharp.Views.Maui.Controls.Hosting;

namespace PrevisaoDoTempo;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseMauiCommunityToolkit()
			.UseSkiaSharp()
			.UseLiveCharts()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		ConfigurePlatformHandlers();

		builder.Services.AddHttpClient<IGeocodingService, OpenMeteoGeocodingService>();
		builder.Services.AddHttpClient<IWeatherService, OpenMeteoWeatherService>();
		builder.Services.AddSingleton<IFavoriteCityService, FavoriteCityPreferencesService>();

		builder.Services.AddTransient<WeatherViewModel>();
		builder.Services.AddTransient<MainPage>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}

	private static void ConfigurePlatformHandlers()
	{
#if WINDOWS
		Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("Borderless", (handler, _) =>
		{
			handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(0);
			handler.PlatformView.Padding = new Microsoft.UI.Xaml.Thickness(0);
		});
#endif
	}
}
