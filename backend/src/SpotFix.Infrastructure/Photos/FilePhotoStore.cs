using SpotFix.Application.Abstractions;

namespace SpotFix.Infrastructure.Photos;

public sealed class FilePhotoStore(string folder) : IPhotoStore
{
    public async Task SaveAsync(Guid reportId, Guid photoId, byte[] jpeg, CancellationToken cancel)
    {
        var path = PathFor(reportId, photoId);
        var partial = $"{path}.{Guid.NewGuid():N}.tmp";
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        try
        {
            await File.WriteAllBytesAsync(partial, jpeg, cancel);
            File.Move(partial, path, overwrite: true);
        }
        finally
        {
            File.Delete(partial);
        }
    }

    public Task<Stream?> OpenAsync(Guid reportId, Guid photoId, CancellationToken cancel)
    {
        var path = PathFor(reportId, photoId);
        return Task.FromResult<Stream?>(File.Exists(path) ? File.OpenRead(path) : null);
    }

    private string PathFor(Guid reportId, Guid photoId) =>
        Path.Combine(folder, reportId.ToString(), $"{photoId}.jpg");
}
