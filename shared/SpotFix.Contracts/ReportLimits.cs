namespace SpotFix.Contracts;

/// <summary>Limits applied by the app for feedback and by the API for enforcement.</summary>
public static class ReportLimits
{
    public const int TitleMin = 5;
    public const int TitleMax = 100;
    public const int DescriptionMin = 10;
    public const int DescriptionMax = 1000;
    public const int PhotosMax = 3;
    public const int ReportsPerDay = 100;
    public const int PhotoMaxBytes = 5 * 1024 * 1024;
    public const int PhotoMaxPixels = 25_000_000;
    public const int PhotoMaxSide = 2048;
}
