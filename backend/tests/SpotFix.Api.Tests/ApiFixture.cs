using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using SpotFix.Api.Tests;
using Xunit;

[assembly: AssemblyFixture(typeof(ApiFixture))]

namespace SpotFix.Api.Tests;

/// <summary>Runs the API on a new database built only from the SQL files, then removes it.</summary>
public sealed class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public static readonly Guid Asha = new("20000000-0000-4000-8000-000000000001");
    public static readonly Guid Ben = new("20000000-0000-4000-8000-000000000002");

    private readonly string _server = new ConfigurationBuilder().AddUserSecrets<Program>().AddEnvironmentVariables().Build()["TestDatabase"]
        ?? throw new InvalidOperationException("Set TestDatabase to a PostgreSQL login that can create databases and roles.");
    private readonly string _name = $"spotfix_test_{Guid.NewGuid():N}";
    private readonly string _photos = Directory.CreateTempSubdirectory("spotfix-tests-").FullName;

    public string Owner => new NpgsqlConnectionStringBuilder(_server) { Database = _name }.ConnectionString;

    public string Restricted => new NpgsqlConnectionStringBuilder(Owner) { Options = "-c role=spotfix_app" }.ConnectionString;

    public async ValueTask InitializeAsync()
    {
        await RunAsync(_server, $"CREATE DATABASE {_name}");
        await RunAsync(Owner, await ReadSqlAsync("spotfix.sql"));
        await RunAsync(Owner, await ReadSqlAsync("sample-data.sql"));
        await RunAsync(Owner, "GRANT spotfix_app TO CURRENT_USER WITH SET TRUE");
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        NpgsqlConnection.ClearAllPools();
        await RunAsync(_server, $"DROP DATABASE {_name} WITH (FORCE)");
        Directory.Delete(_photos, recursive: true);
    }

    public HttpClient SignedInAs(Guid userId)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add(TestSignIn.Header, userId.ToString());
        return client;
    }

    public static Task<string> ReadSqlAsync(string file) =>
        File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "database", file));

    public static async Task RunAsync(string database, string sql)
    {
        await using var source = NpgsqlDataSource.Create(database);
        await using var command = source.CreateCommand(sql);
        await command.ExecuteNonQueryAsync();
    }

    public async Task<long> CountAsync(string table, Guid reportId)
    {
        await using var source = NpgsqlDataSource.Create(Owner);
        await using var command = source.CreateCommand($"SELECT count(*) FROM {table} WHERE report_id = '{reportId}'");
        return (long)(await command.ExecuteScalarAsync())!;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:SpotFix", Restricted);
        builder.UseSetting("PhotoFolder", _photos);
        builder.ConfigureTestServices(services => services
            .AddAuthentication(TestSignIn.Scheme)
            .AddScheme<AuthenticationSchemeOptions, TestSignIn>(TestSignIn.Scheme, null));
    }

    private sealed class TestSignIn(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public new const string Scheme = "Test";
        public const string Header = "X-Test-User";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (Request.Headers[Header].FirstOrDefault() is not { } userId) return Task.FromResult(AuthenticateResult.NoResult());
            var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId)], Scheme));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(user, Scheme)));
        }
    }
}
