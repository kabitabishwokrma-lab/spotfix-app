namespace SpotFix.Mobile.Core.Abstractions;

/// <summary>Small secrets held by the platform keychain or keystore.</summary>
public interface ISecureStore
{
    Task<string?> GetAsync(string key);
    Task SetAsync(string key, string value);
}

public interface IPhotoService
{
    /// <summary>Returns null when the user cancels.</summary>
    Task<byte[]?> TakeAsync();

    /// <summary>Returns null when the user cancels.</summary>
    Task<byte[]?> ChooseAsync();
}

public interface ILocationService
{
    Task<DeviceLocation> GetCurrentAsync();
}

public sealed record DeviceLocation(double Latitude, double Longitude, double? AccuracyMetres);

/// <summary>A device feature is missing or refused. The message is safe to show.</summary>
public sealed class DeviceFeatureException(string message) : Exception(message);
