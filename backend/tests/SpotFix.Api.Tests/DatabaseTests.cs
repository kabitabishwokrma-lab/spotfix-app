using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SpotFix.Infrastructure.Data;
using Xunit;

namespace SpotFix.Api.Tests;

public sealed class DatabaseTests(ApiFixture api)
{
    [Fact]
    public async Task Sql_file_matches_the_migrations()
    {
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SpotFixDbContext>();

        Assert.False(db.Database.HasPendingModelChanges());
        Assert.Equal(
            db.GetService<IMigrator>().GenerateScript().Trim(),
            (await ApiFixture.ReadSqlAsync("spotfix.sql")).Trim(),
            ignoreLineEndingDifferences: true);
    }

    [Theory]
    [InlineData("DELETE FROM reports")]
    [InlineData("UPDATE status_history SET comment = 'changed'")]
    [InlineData("DELETE FROM audit_entries")]
    [InlineData("SELECT * FROM sessions")]
    [InlineData("UPDATE categories SET name = 'changed'")]
    [InlineData("DROP TABLE reports")]
    public async Task Api_role_cannot_do_more_than_it_needs(string sql)
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => ApiFixture.RunAsync(api.Restricted, sql));
        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, error.SqlState);
    }

    [Theory]
    [InlineData("UPDATE reports SET title = 'Hole'")]
    [InlineData("UPDATE reports SET latitude = 91")]
    [InlineData("UPDATE reports SET status = 'Unknown'")]
    [InlineData("UPDATE reports SET reference = NULL")]
    public async Task Database_refuses_invalid_reports(string sql)
    {
        var error = await Assert.ThrowsAsync<PostgresException>(() => ApiFixture.RunAsync(api.Owner, sql));
        Assert.Equal(PostgresErrorCodes.CheckViolation, error.SqlState);
    }

    [Fact]
    public async Task Outdated_change_is_refused()
    {
        var cancel = TestContext.Current.CancellationToken;
        var id = new Guid("30000000-0000-4000-8000-000000000002");
        using var scope = api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SpotFixDbContext>();
        var report = await db.Reports.SingleAsync(r => r.Id == id, cancel);
        await ApiFixture.RunAsync(api.Owner, $"UPDATE reports SET version = version + 1 WHERE id = '{id}'");

        db.Entry(report).Property(r => r.Version).CurrentValue++;

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db.SaveChangesAsync(cancel));
    }
}
