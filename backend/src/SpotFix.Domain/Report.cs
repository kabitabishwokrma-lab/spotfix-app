namespace SpotFix.Domain;

public enum ReportStatus
{
    Pending,
    UnderReview,
    InProgress,
    Resolved,
    Rejected,
}

/// <summary>A draft until it is submitted. Its content never changes after it is first saved.</summary>
public sealed class Report
{
    public required Guid Id { get; init; }
    public required Guid OwnerId { get; init; }
    public required Guid CategoryId { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }
    public required double Latitude { get; init; }
    public required double Longitude { get; init; }
    public double? AccuracyMetres { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }

    public ReportStatus Status { get; private set; } = ReportStatus.Pending;
    public string? Reference { get; private set; }
    public DateTimeOffset? SubmittedAt { get; private set; }
    public int Version { get; private set; } = 1;
    public List<ReportPhoto> Photos { get; init; } = [];

    public bool IsSubmitted => SubmittedAt is not null;
    public bool IsComplete => Photos.Count > 0 && Photos.All(photo => photo.IsStored);

    public bool HasSameContent(Report other) =>
        CategoryId == other.CategoryId
        && Title == other.Title
        && Description == other.Description
        && Latitude.Equals(other.Latitude)
        && Longitude.Equals(other.Longitude)
        && Nullable.Equals(AccuracyMetres, other.AccuracyMetres)
        && Photos.Select(photo => photo.Id).ToHashSet().SetEquals(other.Photos.Select(photo => photo.Id));

    public void Submit(string reference, DateTimeOffset now)
    {
        if (IsSubmitted || !IsComplete)
            throw new InvalidOperationException("Only a complete draft can be submitted.");
        Reference = reference;
        SubmittedAt = now;
        Version++;
    }
}
