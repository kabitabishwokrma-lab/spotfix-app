namespace SpotFix.Contracts;

public sealed record CategoryResponse(Guid Id, string Name);

/// <summary>The app chooses the report and photo IDs, so a repeated request is recognised.</summary>
public sealed record SaveReportRequest(
    Guid CategoryId,
    string Title,
    string Description,
    double Latitude,
    double Longitude,
    IReadOnlyList<Guid> PhotoIds,
    double? AccuracyMetres = null);

public sealed record PhotoResponse(Guid Id, bool IsUploaded);

public sealed record ReportResponse(
    Guid Id,
    string? Reference,
    string Status,
    Guid CategoryId,
    string Title,
    string Description,
    double Latitude,
    double Longitude,
    double? AccuracyMetres,
    IReadOnlyList<PhotoResponse> Photos,
    DateTimeOffset CreatedAt,
    DateTimeOffset? SubmittedAt,
    int Version);
