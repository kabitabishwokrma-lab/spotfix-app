using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SpotFix.Contracts;
using SpotFix.Mobile.Core.Abstractions;
using SpotFix.Mobile.Core.Offline;

namespace SpotFix.Mobile.Core.ViewModels;

public sealed partial class CreateReportViewModel(
    IDraftStore drafts,
    IPhotoService photos,
    ILocationService locations,
    TimeProvider clock) : ObservableObject
{
    private DeviceLocation? _location;

    [ObservableProperty]
    public partial string Title { get; set; } = "";

    [ObservableProperty]
    public partial string Description { get; set; } = "";

    [ObservableProperty]
    public partial string? TitleError { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPhoto))]
    public partial byte[]? Photo { get; set; }

    [ObservableProperty]
    public partial string LocationText { get; set; } = "No location added";

    [ObservableProperty]
    public partial string? Message { get; set; }

    [ObservableProperty]
    public partial bool IsError { get; set; }

    public bool HasPhoto => Photo is not null;

    [RelayCommand]
    private Task TakePhotoAsync() => UseDeviceAsync(async () => Photo = await photos.TakeAsync() ?? Photo);

    [RelayCommand]
    private Task ChoosePhotoAsync() => UseDeviceAsync(async () => Photo = await photos.ChooseAsync() ?? Photo);

    [RelayCommand]
    private void RemovePhoto() => Photo = null;

    [RelayCommand]
    private Task AddLocationAsync() => UseDeviceAsync(async () =>
    {
        _location = await locations.GetCurrentAsync();
        LocationText = FormattableString.Invariant($"{_location.Latitude:F5}, {_location.Longitude:F5}");
    });

    [RelayCommand]
    private async Task SaveDraftAsync()
    {
        // Drafts may be incomplete; only the title is needed to recognise one later.
        var title = Title.Trim();
        TitleError = title.Length is < ReportLimits.TitleMin or > ReportLimits.TitleMax
            ? $"Use {ReportLimits.TitleMin}–{ReportLimits.TitleMax} characters for the title."
            : null;
        if (TitleError is not null)
        {
            Message = null;
            return;
        }

        try
        {
            await drafts.SaveAsync(
                new Draft(Guid.NewGuid(), title, Description.Trim(), _location?.Latitude, _location?.Longitude, HasPhoto, clock.GetUtcNow()),
                Photo);
        }
        catch (Exception)
        {
            // Keep the form filled in so nothing the user typed is lost.
            Show("The draft could not be saved. Your details are still here, so please try again.", isError: true);
            return;
        }

        Title = Description = "";
        Photo = null;
        _location = null;
        LocationText = "No location added";
        Show("Draft saved on this phone.", isError: false);
    }

    private async Task UseDeviceAsync(Func<Task> action)
    {
        Message = null;
        try
        {
            await action();
        }
        catch (DeviceFeatureException error)
        {
            Show(error.Message, isError: true);
        }
    }

    private void Show(string message, bool isError)
    {
        IsError = isError;
        Message = message;
    }
}
