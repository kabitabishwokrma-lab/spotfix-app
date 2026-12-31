using SpotFix.Mobile.Core.ViewModels;

namespace SpotFix.Mobile.Views;

public partial class CreateReportPage : ContentPage
{
    public CreateReportPage(CreateReportViewModel model)
    {
        InitializeComponent();
        BindingContext = model;
    }
}
