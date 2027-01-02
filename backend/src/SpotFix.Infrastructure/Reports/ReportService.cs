using System.Linq.Expressions;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SpotFix.Application.Abstractions;
using SpotFix.Application.Reports;
using SpotFix.Contracts;
using SpotFix.Domain;
using SpotFix.Infrastructure.Data;

namespace SpotFix.Infrastructure.Reports;

public sealed class ReportService(
    SpotFixDbContext db,
    IImageProcessor images,
    IPhotoStore store,
    TimeProvider clock) : IReportService
{
    public async Task<IReadOnlyList<CategoryResponse>> GetCategoriesAsync(CancellationToken cancel) =>
        await db.Categories.Where(c => c.IsActive).OrderBy(c => c.Name)
            .Select(c => new CategoryResponse(c.Id, c.Name)).ToListAsync(cancel);

    public async Task<ReportResult> GetAsync(Guid ownerId, Guid reportId, CancellationToken cancel) =>
        await FindAsync(ownerId, reportId, cancel) is { } report
            ? ReportResult.Ok(ToResponse(report))
            : ReportResult.NotFound;

    public async Task<ReportResult> SaveDraftAsync(
        Guid ownerId, Guid reportId, SaveReportRequest request, CancellationToken cancel)
    {
        if (ReportRules.FindProblem(request) is { } problem)
            return ReportResult.Failed(ReportError.Invalid, problem);

        var now = clock.GetUtcNow();
        var draft = new Report
        {
            Id = reportId,
            OwnerId = ownerId,
            CategoryId = request.CategoryId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            AccuracyMetres = request.AccuracyMetres,
            CreatedAt = now,
            Photos = [.. request.PhotoIds.Select(id => new ReportPhoto { Id = id })],
        };

        await using var transaction = await db.Database.BeginTransactionAsync(cancel);
        // One save at a time per person keeps repeats and the daily limit correct.
        await db.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({ownerId.ToString()}, 0))", cancel);

        if (await FindAsync(ownerId, reportId, cancel) is { } existing)
            return existing.HasSameContent(draft)
                ? ReportResult.Ok(ToResponse(existing))
                : ReportResult.Failed(ReportError.Conflict, "This report was already saved with different details.");

        var since = now.AddDays(-1);
        if (await db.Reports.CountAsync(r => r.OwnerId == ownerId && r.CreatedAt > since, cancel) >= ReportLimits.ReportsPerDay)
            return ReportResult.Failed(ReportError.LimitReached, "You have reached today's report limit. Try again tomorrow.");
        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId && c.IsActive, cancel))
            return ReportResult.Failed(ReportError.Invalid, "Choose a category from the list.");

        db.Reports.Add(draft);
        try
        {
            await db.SaveChangesAsync(cancel);
        }
        catch (DbUpdateException error) when (error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return ReportResult.Failed(ReportError.Conflict, "This report or photo ID is already in use.");
        }
        await transaction.CommitAsync(cancel);
        return ReportResult.Ok(ToResponse(draft));
    }

    public async Task<ReportResult> UploadPhotoAsync(
        Guid ownerId, Guid reportId, Guid photoId, byte[] upload, CancellationToken cancel)
    {
        // Checked before decoding, so nobody can make the server process photos for a report they don't own.
        if (!await db.Reports.AnyAsync(OwnedPhoto(ownerId, reportId, photoId), cancel)) return ReportResult.NotFound;

        var processed = images.Process(upload);
        if (processed.Jpeg is not { } jpeg) return ReportResult.Failed(ReportError.Invalid, Describe(processed.Error));
        var hash = Convert.ToHexStringLower(SHA256.HashData(upload));

        await using var transaction = await db.Database.BeginTransactionAsync(cancel);
        var report = await LockAsync(ownerId, reportId, cancel);
        var photo = report.Photos.Single(p => p.Id == photoId);
        if (photo.IsStored)
            return photo.UploadHash == hash
                ? ReportResult.Ok(ToResponse(report))
                : ReportResult.Failed(ReportError.Conflict, "A different photo was already uploaded.");

        await store.SaveAsync(reportId, photoId, jpeg, cancel);
        photo.MarkStored(hash, jpeg.Length, clock.GetUtcNow());
        await db.SaveChangesAsync(cancel);
        await transaction.CommitAsync(cancel);
        return ReportResult.Ok(ToResponse(report));
    }

    public async Task<ReportResult> SubmitAsync(Guid ownerId, Guid reportId, CancellationToken cancel)
    {
        if (!await db.Reports.AnyAsync(r => r.Id == reportId && r.OwnerId == ownerId, cancel)) return ReportResult.NotFound;

        await using var transaction = await db.Database.BeginTransactionAsync(cancel);
        var report = await LockAsync(ownerId, reportId, cancel);
        if (report.IsSubmitted) return ReportResult.Ok(ToResponse(report));
        if (!report.IsComplete) return ReportResult.Failed(ReportError.Conflict, "Upload every photo before submitting.");

        var number = await db.Database.SqlQuery<long>($"SELECT nextval('report_references') AS \"Value\"").SingleAsync(cancel);
        var now = clock.GetUtcNow();
        report.Submit($"SF-{number:D6}", now);
        db.StatusHistory.Add(new StatusChange { ReportId = reportId, NewStatus = report.Status, ChangedById = ownerId, ChangedAt = now });
        db.Notifications.Add(new Notification
        {
            UserId = ownerId,
            ReportId = reportId,
            Message = $"We received your report {report.Reference}.",
            CreatedAt = now,
        });
        db.AuditEntries.Add(new AuditEntry { ActorId = ownerId, Action = "report.submitted", ReportId = reportId, CreatedAt = now });
        await db.SaveChangesAsync(cancel);
        await transaction.CommitAsync(cancel);
        return ReportResult.Ok(ToResponse(report));
    }

    public async Task<Stream?> OpenPhotoAsync(Guid ownerId, Guid reportId, Guid photoId, CancellationToken cancel) =>
        await db.Reports.AnyAsync(OwnedPhoto(ownerId, reportId, photoId), cancel)
            ? await store.OpenAsync(reportId, photoId, cancel)
            : null;

    private static Expression<Func<Report, bool>> OwnedPhoto(Guid ownerId, Guid reportId, Guid photoId) =>
        r => r.Id == reportId && r.OwnerId == ownerId && r.Photos.Any(p => p.Id == photoId);

    private Task<Report?> FindAsync(Guid ownerId, Guid reportId, CancellationToken cancel) =>
        db.Reports.AsNoTracking().Include(r => r.Photos)
            .SingleOrDefaultAsync(r => r.Id == reportId && r.OwnerId == ownerId, cancel);

    /// <summary>Holds the report until the transaction ends, so simultaneous requests take turns.</summary>
    private async Task<Report> LockAsync(Guid ownerId, Guid reportId, CancellationToken cancel)
    {
        var report = await db.Reports
            .FromSql($"SELECT * FROM reports WHERE id = {reportId} AND owner_id = {ownerId} FOR UPDATE")
            .SingleAsync(cancel);
        await db.Entry(report).Collection(r => r.Photos).LoadAsync(cancel);
        return report;
    }

    private static string Describe(ImageError error) => error switch
    {
        ImageError.Empty => "The photo is empty.",
        ImageError.TooLarge => "The photo is larger than 5 MB.",
        ImageError.TooManyPixels => "The photo has too many pixels.",
        ImageError.Unsupported => "Use a JPEG or PNG photo.",
        _ => "The photo couldn't be read.",
    };

    private static ReportResponse ToResponse(Report r) => new(
        r.Id, r.Reference, r.Status.ToString(), r.CategoryId, r.Title, r.Description,
        r.Latitude, r.Longitude, r.AccuracyMetres,
        [.. r.Photos.Select(p => new PhotoResponse(p.Id, p.IsStored))],
        r.CreatedAt, r.SubmittedAt, r.Version);
}
