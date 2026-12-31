using SpotFix.Mobile.Core.ViewModels;

namespace SpotFix.Mobile.Views;

public partial class HomePage : ContentPage
{
    private readonly HomeViewModel _model;

    public HomePage(HomeViewModel model)
    {
        InitializeComponent();
        BindingContext = _model = model;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _model.RefreshCommand.Execute(null);
    }

    private async void OnReportClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//report");
}
