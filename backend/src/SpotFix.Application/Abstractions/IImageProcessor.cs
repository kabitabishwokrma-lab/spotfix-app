namespace SpotFix.Application.Abstractions;

public interface IImageProcessor
{
    /// <summary>Decodes an untrusted upload and returns a clean JPEG without metadata.</summary>
    ImageResult Process(byte[] upload);
}

public enum ImageError
{
    None,
    Empty,
    TooLarge,
    Unsupported,
    TooManyPixels,
    Corrupt,
}

public sealed record ImageResult(byte[]? Jpeg, int Width, int Height, ImageError Error)
{
    public static ImageResult Rejected(ImageError error) => new(null, 0, 0, error);
}
