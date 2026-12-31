using SkiaSharp;
using SpotFix.Application.Abstractions;
using SpotFix.Contracts;

namespace SpotFix.Infrastructure.Imaging;

public sealed class SkiaImageProcessor : IImageProcessor
{
    private const int JpegQuality = 85;

    public ImageResult Process(byte[] upload)
    {
        if (upload.Length == 0) return ImageResult.Rejected(ImageError.Empty);
        if (upload.Length > ReportLimits.PhotoMaxBytes) return ImageResult.Rejected(ImageError.TooLarge);

        using var data = SKData.CreateCopy(upload);
        using var codec = SKCodec.Create(data);
        // The format comes from the bytes, never from a file name or content type.
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png))
            return ImageResult.Rejected(ImageError.Unsupported);

        // Check dimensions from the header before allocating pixels.
        var info = codec.Info;
        if ((long)info.Width * info.Height > ReportLimits.PhotoMaxPixels)
            return ImageResult.Rejected(ImageError.TooManyPixels);

        using var source = new SKBitmap(new SKImageInfo(info.Width, info.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
        if (codec.GetPixels(source.Info, source.GetPixels()) != SKCodecResult.Success)
            return ImageResult.Rejected(ImageError.Corrupt);

        using var clean = Render(source, codec.EncodedOrigin);
        using var image = SKImage.FromBitmap(clean);
        using var jpeg = image.Encode(SKEncodedImageFormat.Jpeg, JpegQuality);
        return new ImageResult(jpeg.ToArray(), clean.Width, clean.Height, ImageError.None);
    }

    /// <summary>Applies the camera rotation, scales down and flattens onto white.</summary>
    private static SKBitmap Render(SKBitmap source, SKEncodedOrigin origin)
    {
        float w = source.Width, h = source.Height;
        // Maps source pixels to upright pixels for each EXIF orientation.
        var upright = origin switch
        {
            SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, w, 0, 1, 0, 0, 0, 1),
            SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, w, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, h, 0, 0, 1),
            SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightTop => new SKMatrix(0, -1, h, 1, 0, 0, 0, 0, 1),
            SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, h, -1, 0, w, 0, 0, 1),
            SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, w, 0, 0, 1),
            _ => SKMatrix.Identity,
        };
        var swapped = origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop
            or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var (width, height) = swapped ? (h, w) : (w, h);
        var scale = Math.Min(1f, ReportLimits.PhotoMaxSide / Math.Max(width, height));

        var target = new SKBitmap(new SKImageInfo(
            Math.Max(1, (int)MathF.Round(width * scale)),
            Math.Max(1, (int)MathF.Round(height * scale)),
            SKColorType.Rgba8888, SKAlphaType.Opaque));
        using var canvas = new SKCanvas(target);
        using var pixels = SKImage.FromBitmap(source);
        canvas.Clear(SKColors.White);
        canvas.Scale(scale);
        canvas.Concat(upright);
        canvas.DrawImage(pixels, 0, 0, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
        return target;
    }
}
