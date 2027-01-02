namespace SpotFix.Domain;

public sealed class User
{
    public required Guid Id { get; init; }
    public required string Email { get; set; }
    public required string FullName { get; set; }
    public required DateTimeOffset CreatedAt { get; init; }
}

public sealed class Session
{
    public required Guid Id { get; init; }
    public required Guid UserId { get; init; }
    public required string RefreshTokenHash { get; set; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}

public sealed class DeletionRequest
{
    public required Guid Id { get; init; }
    public required Guid UserId { get; init; }
    public required DateTimeOffset RequestedAt { get; init; }
    public DateTimeOffset? CompletedAt { get; set; }
}

public sealed class Category
{
    public required Guid Id { get; init; }
    public required string Name { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class StatusChange
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required Guid ReportId { get; init; }
    public ReportStatus? OldStatus { get; init; }
    public required ReportStatus NewStatus { get; init; }
    public required Guid ChangedById { get; init; }
    public string? Comment { get; init; }
    public required DateTimeOffset ChangedAt { get; init; }
}

public sealed class Notification
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required Guid UserId { get; init; }
    public required Guid ReportId { get; init; }
    public required string Message { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? ReadAt { get; set; }
}

public sealed class AuditEntry
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required Guid ActorId { get; init; }
    public required string Action { get; init; }
    public Guid? ReportId { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
}
