namespace SpotFix.Application.Abstractions;

/// <summary>Private storage. Callers check who may see a photo before opening it.</summary>
public interface IPhotoStore
{
    Task SaveAsync(Guid reportId, Guid photoId, byte[] jpeg, CancellationToken cancel);

    Task<Stream?> OpenAsync(Guid reportId, Guid photoId, CancellationToken cancel);
}
