using SpotFix.Contracts;

namespace SpotFix.Application.Reports;

/// <summary>Every call is limited to the owner's reports. Repeating a successful call is safe.</summary>
public interface IReportService
{
    Task<IReadOnlyList<CategoryResponse>> GetCategoriesAsync(CancellationToken cancel);

    Task<ReportResult> GetAsync(Guid ownerId, Guid reportId, CancellationToken cancel);

    Task<ReportResult> SaveDraftAsync(Guid ownerId, Guid reportId, SaveReportRequest request, CancellationToken cancel);

    Task<ReportResult> UploadPhotoAsync(Guid ownerId, Guid reportId, Guid photoId, byte[] upload, CancellationToken cancel);

    Task<ReportResult> SubmitAsync(Guid ownerId, Guid reportId, CancellationToken cancel);

    Task<Stream?> OpenPhotoAsync(Guid ownerId, Guid reportId, Guid photoId, CancellationToken cancel);
}

public enum ReportError
{
    None,
    NotFound,
    Invalid,
    Conflict,
    LimitReached,
}

public sealed record ReportResult(ReportResponse? Report, ReportError Error, string? Message)
{
    public static ReportResult Ok(ReportResponse report) => new(report, ReportError.None, null);

    public static ReportResult Failed(ReportError error, string message) => new(null, error, message);

    public static ReportResult NotFound { get; } = Failed(ReportError.NotFound, "Report not found.");
}
