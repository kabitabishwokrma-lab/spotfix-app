using System.Text;
using SkiaSharp;
using SpotFix.Application.Abstractions;
using SpotFix.Contracts;
using SpotFix.Infrastructure.Imaging;
using Xunit;

namespace SpotFix.UnitTests;

public sealed class SkiaImageProcessorTests
{
    private readonly SkiaImageProcessor _processor = new();

    [Theory]
    [InlineData(SKEncodedImageFormat.Jpeg)]
    [InlineData(SKEncodedImageFormat.Png)]
    public void Valid_photo_becomes_a_jpeg(SKEncodedImageFormat format)
    {
        var result = _processor.Process(Photo(400, 300, format));

        Assert.Equal(ImageError.None, result.Error);
        Assert.Equal((400, 300), (result.Width, result.Height));
        Assert.Equal([0xFF, 0xD8, 0xFF], result.Jpeg![..3]);
    }

    [Fact]
    public void Large_photo_is_scaled_down()
    {
        var result = _processor.Process(Photo(4096, 1024, SKEncodedImageFormat.Jpeg));

        Assert.Equal((ReportLimits.PhotoMaxSide, 512), (result.Width, result.Height));
    }

    [Fact]
    public void Metadata_is_removed_and_rotation_is_applied()
    {
        var upload = WithExif(Photo(400, 200, SKEncodedImageFormat.Jpeg), orientation: 6);

        var result = _processor.Process(upload);

        Assert.True(Contains(upload, "Exif"));
        Assert.False(Contains(result.Jpeg!, "Exif"));
        Assert.Equal((200, 400), (result.Width, result.Height));
        // Rotating 90° clockwise moves the red left half to the top.
        using var output = SKBitmap.Decode(result.Jpeg);
        Assert.True(output.GetPixel(100, 50).Red > 200);
        Assert.True(output.GetPixel(100, 350).Blue > 200);
    }

    [Fact]
    public void Unsafe_uploads_are_rejected()
    {
        var photo = Photo(400, 300, SKEncodedImageFormat.Jpeg);

        Assert.Equal(ImageError.Empty, _processor.Process([]).Error);
        Assert.Equal(ImageError.TooLarge, _processor.Process(new byte[ReportLimits.PhotoMaxBytes + 1]).Error);
        Assert.Equal(ImageError.Unsupported, _processor.Process("<script>not a photo</script>"u8.ToArray()).Error);
        Assert.Equal(ImageError.Unsupported, _processor.Process(Photo(40, 30, SKEncodedImageFormat.Webp)).Error);
        Assert.Equal(ImageError.Corrupt, _processor.Process(photo[..(photo.Length / 2)]).Error);
        Assert.Equal(ImageError.TooManyPixels, _processor.Process(Photo(6000, 5000, SKEncodedImageFormat.Png)).Error);
    }

    /// <summary>Red on the left half and blue on the right.</summary>
    private static byte[] Photo(int width, int height, SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(width, height);
        using var canvas = new SKCanvas(bitmap);
        using var red = new SKPaint { Color = SKColors.Red };
        canvas.Clear(SKColors.Blue);
        canvas.DrawRect(0, 0, width / 2f, height, red);
        using var data = bitmap.Encode(format, 90);
        return data.ToArray();
    }

    private static byte[] WithExif(byte[] jpeg, byte orientation)
    {
        byte[] exif =
        [
            0xFF, 0xE1, 0x00, 0x22, .. "Exif\0\0"u8, .. "MM"u8, 0x00, 0x2A, 0x00, 0x00, 0x00, 0x08,
            0x00, 0x01, 0x01, 0x12, 0x00, 0x03, 0x00, 0x00, 0x00, 0x01, 0x00, orientation, 0x00, 0x00,
            0x00, 0x00, 0x00, 0x00,
        ];
        return [.. jpeg[..2], .. exif, .. jpeg[2..]];
    }

    private static bool Contains(byte[] bytes, string text) =>
        bytes.AsSpan().IndexOf(Encoding.ASCII.GetBytes(text)) >= 0;
}
