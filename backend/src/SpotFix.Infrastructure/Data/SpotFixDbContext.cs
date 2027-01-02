using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using SpotFix.Domain;

namespace SpotFix.Infrastructure.Data;

public sealed partial class SpotFixDbContext(DbContextOptions<SpotFixDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<DeletionRequest> DeletionRequests => Set<DeletionRequest>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<ReportPhoto> ReportPhotos => Set<ReportPhoto>();
    public DbSet<StatusChange> StatusHistory => Set<StatusChange>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configuration) =>
        configuration.Properties<ReportStatus>().HaveConversion<string>().HaveMaxLength(20);

    protected override void OnModelCreating(ModelBuilder model)
    {
        const string statuses = "('Pending', 'UnderReview', 'InProgress', 'Resolved', 'Rejected')";

        model.HasSequence<long>("report_references");

        model.Entity<User>(user =>
        {
            user.Property(u => u.Email).HasMaxLength(254);
            user.Property(u => u.FullName).HasMaxLength(80);
            user.HasIndex(u => u.Email).IsUnique();
            user.ToTable(t =>
            {
                t.HasCheckConstraint("ck_users_email", "email = lower(email)");
                t.HasCheckConstraint("ck_users_full_name", "length(trim(full_name)) >= 2");
            });
        });

        model.Entity<Session>(session =>
        {
            session.Property(s => s.RefreshTokenHash).HasMaxLength(64);
            session.HasIndex(s => s.RefreshTokenHash).IsUnique();
            session.HasOne<User>().WithMany().HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Restrict);
            session.ToTable(t => t.HasCheckConstraint("ck_sessions_expires_at", "expires_at > created_at"));
        });

        model.Entity<DeletionRequest>(request =>
        {
            request.HasIndex(r => r.UserId).IsUnique();
            request.HasOne<User>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<Category>(category =>
        {
            category.Property(c => c.Name).HasMaxLength(80);
            category.HasIndex(c => c.Name).IsUnique();
            category.ToTable(t => t.HasCheckConstraint("ck_categories_name", "length(trim(name)) >= 2"));
            category.HasData(StartingCategories.All);
        });

        model.Entity<Report>(report =>
        {
            report.Property(r => r.Title).HasMaxLength(100);
            report.Property(r => r.Description).HasMaxLength(1000);
            report.Property(r => r.Reference).HasMaxLength(20);
            report.Property(r => r.Version).IsConcurrencyToken();
            report.HasIndex(r => r.Reference).IsUnique();
            report.HasIndex(r => new { r.OwnerId, r.CreatedAt });
            report.HasIndex(r => new { r.Status, r.SubmittedAt });
            report.HasOne<User>().WithMany().HasForeignKey(r => r.OwnerId).OnDelete(DeleteBehavior.Restrict);
            report.HasOne<Category>().WithMany().HasForeignKey(r => r.CategoryId).OnDelete(DeleteBehavior.Restrict);
            report.HasMany(r => r.Photos).WithOne().HasForeignKey(p => p.ReportId).OnDelete(DeleteBehavior.Restrict);
            report.ToTable(t =>
            {
                t.HasCheckConstraint("ck_reports_title", "length(trim(title)) >= 5");
                t.HasCheckConstraint("ck_reports_description", "length(trim(description)) >= 10");
                t.HasCheckConstraint("ck_reports_latitude", "latitude BETWEEN -90 AND 90");
                t.HasCheckConstraint("ck_reports_longitude", "longitude BETWEEN -180 AND 180");
                t.HasCheckConstraint("ck_reports_accuracy", "accuracy_metres >= 0 AND accuracy_metres < 'Infinity'");
                t.HasCheckConstraint("ck_reports_status", $"status IN {statuses}");
                t.HasCheckConstraint("ck_reports_submitted", "(reference IS NULL) = (submitted_at IS NULL)");
                t.HasCheckConstraint("ck_reports_draft_status", "submitted_at IS NOT NULL OR status = 'Pending'");
            });
        });

        model.Entity<ReportPhoto>(photo =>
        {
            photo.Property(p => p.Id).ValueGeneratedNever();
            photo.Property(p => p.UploadHash).HasMaxLength(64);
            photo.ToTable(t =>
            {
                t.HasCheckConstraint("ck_report_photos_byte_size", "byte_size > 0");
                t.HasCheckConstraint("ck_report_photos_stored", "num_nulls(upload_hash, byte_size, stored_at) IN (0, 3)");
            });
        });

        model.Entity<StatusChange>(change =>
        {
            change.Property(c => c.Comment).HasMaxLength(500);
            change.HasIndex(c => new { c.ReportId, c.ChangedAt });
            change.HasOne<Report>().WithMany().HasForeignKey(c => c.ReportId).OnDelete(DeleteBehavior.Restrict);
            change.HasOne<User>().WithMany().HasForeignKey(c => c.ChangedById).OnDelete(DeleteBehavior.Restrict);
            change.ToTable(t =>
            {
                t.HasCheckConstraint("ck_status_history_old_status", $"old_status IN {statuses}");
                t.HasCheckConstraint("ck_status_history_new_status", $"new_status IN {statuses}");
            });
        });

        model.Entity<Notification>(notification =>
        {
            notification.Property(n => n.Message).HasMaxLength(300);
            notification.HasIndex(n => new { n.UserId, n.CreatedAt });
            notification.HasOne<User>().WithMany().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Restrict);
            notification.HasOne<Report>().WithMany().HasForeignKey(n => n.ReportId).OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<AuditEntry>(entry =>
        {
            entry.Property(e => e.Action).HasMaxLength(50);
            entry.HasOne<User>().WithMany().HasForeignKey(e => e.ActorId).OnDelete(DeleteBehavior.Restrict);
            entry.HasOne<Report>().WithMany().HasForeignKey(e => e.ReportId).OnDelete(DeleteBehavior.Restrict);
        });

        UseSnakeCase(model);
    }

    private static void UseSnakeCase(ModelBuilder model)
    {
        foreach (var entity in model.Model.GetEntityTypes())
        {
            entity.SetTableName(SnakeCase(entity.GetTableName()!));
            foreach (var property in entity.GetProperties()) property.SetColumnName(SnakeCase(property.Name));
            foreach (var key in entity.GetKeys()) key.SetName(SnakeCase(key.GetName()!));
            foreach (var key in entity.GetForeignKeys()) key.SetConstraintName(SnakeCase(key.GetConstraintName()!));
            foreach (var index in entity.GetIndexes()) index.SetDatabaseName(SnakeCase(index.GetDatabaseName()!));
        }
    }

    private static string SnakeCase(string name) => WordStart().Replace(name, "_$0").ToLowerInvariant();

    [GeneratedRegex("(?<=[a-z0-9])[A-Z]")]
    private static partial Regex WordStart();
}
