using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SpotFix.Mobile.Core.Api;

namespace SpotFix.Mobile.Core.ViewModels;

public sealed partial class HomeViewModel(IApiStatusClient api) : ObservableObject
{
    [ObservableProperty]
    public partial string ConnectionText { get; set; } = "Checking connection…";

    [ObservableProperty]
    public partial bool IsConnected { get; set; }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        IsConnected = await api.IsAvailableAsync();
        ConnectionText = IsConnected
            ? "Connected to SpotFix"
            : "Can't reach SpotFix. You can still save drafts.";
    }
}
