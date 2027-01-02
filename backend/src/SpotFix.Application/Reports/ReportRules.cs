using SpotFix.Contracts;

namespace SpotFix.Application.Reports;

public static class ReportRules
{
    /// <summary>Returns the first problem, or null when the report is valid.</summary>
    public static string? FindProblem(SaveReportRequest request)
    {
        if (!HasLength(request.Title, ReportLimits.TitleMin, ReportLimits.TitleMax))
            return $"Enter a title of {ReportLimits.TitleMin} to {ReportLimits.TitleMax} characters.";
        if (!HasLength(request.Description, ReportLimits.DescriptionMin, ReportLimits.DescriptionMax))
            return $"Enter a description of {ReportLimits.DescriptionMin} to {ReportLimits.DescriptionMax} characters.";
        if (request.Latitude is not (>= -90 and <= 90) || request.Longitude is not (>= -180 and <= 180))
            return "Choose a valid location.";
        if (request.AccuracyMetres is not (null or (>= 0 and < double.PositiveInfinity)))
            return "The location accuracy is not valid.";
        if (request.PhotoIds.Count is 0 or > ReportLimits.PhotosMax)
            return $"Add 1 to {ReportLimits.PhotosMax} photos.";
        if (request.PhotoIds.Distinct().Count() != request.PhotoIds.Count)
            return "Each photo can be added once.";
        return null;
    }

    private static bool HasLength(string text, int min, int max)
    {
        var length = text.Trim().Length;
        return length >= min && length <= max && !text.Contains('\0');
    }
}
