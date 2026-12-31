using SpotFix.Contracts;
using SpotFix.Mobile.Core.Abstractions;

namespace SpotFix.Mobile.Services;

internal sealed class DeviceSecureStore : ISecureStore
{
    public Task<string?> GetAsync(string key) => SecureStorage.Default.GetAsync(key);
    public Task SetAsync(string key, string value) => SecureStorage.Default.SetAsync(key, value);
}

internal sealed class DevicePhotoService : IPhotoService
{
    private static MediaPickerOptions Options => new()
    {
        SelectionLimit = 1,
        MaximumWidth = ReportLimits.PhotoMaxSide,
        MaximumHeight = ReportLimits.PhotoMaxSide,
        CompressionQuality = 85,
        RotateImage = true,
        PreserveMetaData = false,
    };

    // MAUI keeps unencrypted copies here, including the full-size camera original on Android.
    private static string PickerFolder =>
#if ANDROID
        Path.Combine(FileSystem.CacheDirectory, "2203693cc04e0be7f4f024d5f9499e13");
#else
        Path.Combine(Path.GetTempPath(), "maui-mediapicker");
#endif

    // Removes copies left behind if the app was closed while the camera or picker was open.
    public DevicePhotoService() => DeletePickerCopies();

    public async Task<byte[]?> TakeAsync()
    {
        if (!MediaPicker.Default.IsCaptureSupported)
            throw new DeviceFeatureException("This device has no camera. Choose a photo instead.");
        return await RunAsync(
            async () => await MediaPicker.Default.CapturePhotoAsync(Options),
            "Camera access is off. Turn it on in Settings, or choose a photo instead.");
    }

    public Task<byte[]?> ChooseAsync() => RunAsync(
        async () => (await MediaPicker.Default.PickPhotosAsync(Options)).FirstOrDefault(),
        "Photo access is off. Turn it on in Settings, or take a photo instead.");

    private static async Task<byte[]?> RunAsync(Func<Task<FileResult?>> pick, string refused)
    {
        try
        {
            if (await pick() is not { } file) return null;
            await using var stream = await file.OpenReadAsync();
            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory);
            if (memory.Length > ReportLimits.PhotoMaxBytes)
                throw new DeviceFeatureException("That photo is larger than 5 MB. Choose a smaller one.");
            return memory.ToArray();
        }
        catch (PermissionException)
        {
            throw new DeviceFeatureException(refused);
        }
        catch (Exception error) when (error is FeatureNotSupportedException or IOException)
        {
            throw new DeviceFeatureException("That photo couldn't be opened. Try another one.");
        }
        finally
        {
            DeletePickerCopies();
        }
    }

    private static void DeletePickerCopies()
    {
        try
        {
            if (Directory.Exists(PickerFolder)) Directory.Delete(PickerFolder, recursive: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Losing the user's report would be worse. The next photo or launch tries again.
        }
    }
}

internal sealed class DeviceLocationService : ILocationService
{
    private const string Unavailable = "Your location couldn't be found. You can still save the draft without it.";

    public async Task<DeviceLocation> GetCurrentAsync()
    {
        try
        {
            if (await Permissions.RequestAsync<Permissions.LocationWhenInUse>() != PermissionStatus.Granted)
                throw new DeviceFeatureException("Location access is off. You can still save the draft without it.");

            var request = new GeolocationRequest(GeolocationAccuracy.Best, TimeSpan.FromSeconds(15));
            var found = await Geolocation.Default.GetLocationAsync(request);
            return found is null
                ? throw new DeviceFeatureException(Unavailable)
                : new DeviceLocation(found.Latitude, found.Longitude, found.Accuracy);
        }
        catch (Exception error) when (error is FeatureNotSupportedException or FeatureNotEnabledException or PermissionException)
        {
            throw new DeviceFeatureException(Unavailable);
        }
    }
}
