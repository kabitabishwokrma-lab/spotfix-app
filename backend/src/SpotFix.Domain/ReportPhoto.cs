namespace SpotFix.Domain;

/// <summary>Reserved with the draft, then filled in once the cleaned photo is stored.</summary>
public sealed class ReportPhoto
{
    public required Guid Id { get; init; }
    public Guid ReportId { get; init; }
    public string? UploadHash { get; private set; }
    public int? ByteSize { get; private set; }
    public DateTimeOffset? StoredAt { get; private set; }

    public bool IsStored => StoredAt is not null;

    public void MarkStored(string uploadHash, int byteSize, DateTimeOffset now)
    {
        UploadHash = uploadHash;
        ByteSize = byteSize;
        StoredAt = now;
    }
}
