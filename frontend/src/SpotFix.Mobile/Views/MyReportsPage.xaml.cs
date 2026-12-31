using SpotFix.Mobile.Core.ViewModels;

namespace SpotFix.Mobile.Views;

public partial class MyReportsPage : ContentPage
{
    private readonly MyReportsViewModel _model;

    public MyReportsPage(MyReportsViewModel model)
    {
        InitializeComponent();
        BindingContext = _model = model;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _model.LoadCommand.Execute(null);
    }

    private async void OnReportClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//report");

    private async void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: DraftItem item }) return;
        if (await DisplayAlertAsync("Delete this draft?", "It can't be recovered.", "Delete", "Keep"))
            await _model.DeleteCommand.ExecuteAsync(item);
    }
}
