using PrevisaoDoTempo.ViewModels;

namespace PrevisaoDoTempo.Views;

public partial class MainPage : ContentPage
{
    public MainPage(WeatherViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is WeatherViewModel vm)
            _ = vm.InitializeCommand.ExecuteAsync(null);
    }
}
