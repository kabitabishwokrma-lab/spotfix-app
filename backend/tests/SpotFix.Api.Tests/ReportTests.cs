using System.Net;
using System.Net.Http.Json;
using System.Text;
using SkiaSharp;
using SpotFix.Contracts;
using Xunit;

namespace SpotFix.Api.Tests;

public sealed class ReportTests(ApiFixture api)
{
    private static readonly Guid RoadDamage = new("10000000-0000-4000-8000-000000000001");
    private static readonly CancellationToken Cancel = TestContext.Current.CancellationToken;

    private readonly HttpClient _asha = api.SignedInAs(ApiFixture.Asha);
    private readonly HttpClient _ben = api.SignedInAs(ApiFixture.Ben);

    [Fact]
    public async Task Complete_report_is_submitted_once()
    {
        var (id, request) = await SaveDraftAsync(_asha);
        await UploadAsync(_asha, id, request.PhotoIds[0]);

        var first = await ReadAsync(await _asha.PostAsync($"/reports/{id}/submit", null, Cancel));
        var repeat = await ReadAsync(await _asha.PostAsync($"/reports/{id}/submit", null, Cancel));

        Assert.StartsWith("SF-", first.Reference);
        Assert.Equal((first.Reference, first.SubmittedAt), (repeat.Reference, repeat.SubmittedAt));
        foreach (var table in new[] { "status_history", "notifications", "audit_entries" })
            Assert.Equal(1, await api.CountAsync(table, id));
    }

    [Fact]
    public async Task Simultaneous_requests_give_one_reference()
    {
        var id = Guid.NewGuid();
        var request = Draft();
        var saves = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => _asha.PutAsJsonAsync($"/reports/{id}", request, Cancel)));
        Assert.All(saves, save => Assert.Equal(HttpStatusCode.OK, save.StatusCode));

        var photo = Photo();
        var uploads = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => _asha.PutAsync(PhotoUrl(id, request.PhotoIds[0]), new ByteArrayContent(photo), Cancel)));
        Assert.All(uploads, upload => Assert.Equal(HttpStatusCode.OK, upload.StatusCode));

        var submits = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => _asha.PostAsync($"/reports/{id}/submit", null, Cancel)));
        var references = await Task.WhenAll(submits.Select(async submit => (await ReadAsync(submit)).Reference));
        Assert.Single(references.Distinct());
        Assert.Equal(1, await api.CountAsync("status_history", id));
    }

    [Fact]
    public async Task Another_user_cannot_reach_a_report()
    {
        var (id, request) = await SaveDraftAsync(_asha);
        var photo = request.PhotoIds[0];
        await UploadAsync(_asha, id, photo);

        Assert.Equal(HttpStatusCode.NotFound, (await _ben.GetAsync($"/reports/{id}", Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _ben.GetAsync(PhotoUrl(id, photo), Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _ben.PutAsync(PhotoUrl(id, photo), new ByteArrayContent(Photo()), Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _ben.PostAsync($"/reports/{id}/submit", null, Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await _ben.PutAsJsonAsync($"/reports/{id}", request, Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await _ben.PutAsJsonAsync($"/reports/{Guid.NewGuid()}", request, Cancel)).StatusCode);
        Assert.Null((await ReadAsync(await _asha.GetAsync($"/reports/{id}", Cancel))).Reference);
    }

    [Fact]
    public async Task Owner_in_the_request_is_ignored()
    {
        var id = Guid.NewGuid();
        var draft = Draft();
        var forged = new
        {
            ownerId = ApiFixture.Asha,
            draft.CategoryId,
            draft.Title,
            draft.Description,
            draft.Latitude,
            draft.Longitude,
            draft.PhotoIds,
            draft.AccuracyMetres,
        };

        Assert.Equal(HttpStatusCode.OK, (await _ben.PutAsJsonAsync($"/reports/{id}", forged, Cancel)).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await _asha.GetAsync($"/reports/{id}", Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _ben.GetAsync($"/reports/{id}", Cancel)).StatusCode);
    }

    [Fact]
    public async Task Everything_except_health_needs_sign_in()
    {
        var visitor = api.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await visitor.GetAsync("/health", Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync("/categories", Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.GetAsync($"/reports/{Guid.NewGuid()}", Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await visitor.PutAsJsonAsync($"/reports/{Guid.NewGuid()}", Draft(), Cancel)).StatusCode);
    }

    [Fact]
    public async Task Incomplete_report_cannot_be_submitted()
    {
        var (id, request) = await SaveDraftAsync(_asha, Draft() with { PhotoIds = [Guid.NewGuid(), Guid.NewGuid()] });
        await UploadAsync(_asha, id, request.PhotoIds[0]);

        Assert.Equal(HttpStatusCode.Conflict, (await _asha.PostAsync($"/reports/{id}/submit", null, Cancel)).StatusCode);
        Assert.Equal(0, await api.CountAsync("status_history", id));
    }

    [Fact]
    public async Task Saved_content_cannot_be_replaced()
    {
        var (id, request) = await SaveDraftAsync(_asha);
        await UploadAsync(_asha, id, request.PhotoIds[0]);

        Assert.Equal(HttpStatusCode.OK, (await _asha.PutAsJsonAsync($"/reports/{id}", request, Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await _asha.PutAsJsonAsync($"/reports/{id}", request with { Title = "Something else" }, Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict,
            (await _asha.PutAsync(PhotoUrl(id, request.PhotoIds[0]), new ByteArrayContent(Photo(SKColors.Green)), Cancel)).StatusCode);
    }

    [Fact]
    public async Task Invalid_details_are_refused()
    {
        var valid = Draft();
        SaveReportRequest[] invalid =
        [
            valid with { Title = "Hole" },
            valid with { Title = new string('a', ReportLimits.TitleMax + 1) },
            valid with { Title = "Broken\0light" },
            valid with { Description = "   short   " },
            valid with { Latitude = 91 },
            valid with { Longitude = -181 },
            valid with { AccuracyMetres = -1 },
            valid with { PhotoIds = [] },
            valid with { PhotoIds = [.. Enumerable.Range(0, ReportLimits.PhotosMax + 1).Select(_ => Guid.NewGuid())] },
            valid with { PhotoIds = [valid.PhotoIds[0], valid.PhotoIds[0]] },
            valid with { CategoryId = Guid.NewGuid() },
        ];

        foreach (var request in invalid)
            Assert.Equal(HttpStatusCode.BadRequest, (await _asha.PutAsJsonAsync($"/reports/{Guid.NewGuid()}", request, Cancel)).StatusCode);

        using var missing = new StringContent("""{"title":"Only a title"}""", Encoding.UTF8, "application/json");
        Assert.Equal(HttpStatusCode.BadRequest, (await _asha.PutAsync($"/reports/{Guid.NewGuid()}", missing, Cancel)).StatusCode);
    }

    [Fact]
    public async Task Unsafe_photos_are_refused()
    {
        var (id, request) = await SaveDraftAsync(_asha);
        byte[][] uploads = [[], "<script>not a photo</script>"u8.ToArray(), new byte[ReportLimits.PhotoMaxBytes + 1]];

        foreach (var upload in uploads)
            Assert.Equal(HttpStatusCode.BadRequest,
                (await _asha.PutAsync(PhotoUrl(id, request.PhotoIds[0]), new ByteArrayContent(upload), Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await _asha.PutAsync(PhotoUrl(id, Guid.NewGuid()), new ByteArrayContent(Photo()), Cancel)).StatusCode);
    }

    [Fact]
    public async Task Owner_can_download_the_private_photo()
    {
        var (id, request) = await SaveDraftAsync(_asha);
        Assert.Equal(HttpStatusCode.NotFound, (await _asha.GetAsync(PhotoUrl(id, request.PhotoIds[0]), Cancel)).StatusCode);
        await UploadAsync(_asha, id, request.PhotoIds[0]);

        var response = await _asha.GetAsync(PhotoUrl(id, request.PhotoIds[0]), Cancel);

        Assert.Equal("image/jpeg", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl is { NoStore: true, Private: true });
        Assert.Equal([0xFF, 0xD8, 0xFF], (await response.Content.ReadAsByteArrayAsync(Cancel))[..3]);
    }

    [Fact]
    public async Task Daily_limit_is_enforced()
    {
        var user = Guid.NewGuid();
        await ApiFixture.RunAsync(api.Owner, $"""
            INSERT INTO users (id, email, full_name, created_at) VALUES ('{user}', '{user}@example.com', 'Busy Example', now());
            INSERT INTO reports (id, owner_id, category_id, title, description, latitude, longitude, created_at, status, version)
            SELECT gen_random_uuid(), '{user}', '{RoadDamage}', 'Sample title', 'Sample description', 0, 0, now(), 'Pending', 1
            FROM generate_series(1, {ReportLimits.ReportsPerDay - 1});
            """);
        var client = api.SignedInAs(user);

        Assert.Equal(HttpStatusCode.OK, (await client.PutAsJsonAsync($"/reports/{Guid.NewGuid()}", Draft(), Cancel)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await client.PutAsJsonAsync($"/reports/{Guid.NewGuid()}", Draft(), Cancel)).StatusCode);
    }

    private static SaveReportRequest Draft() =>
        new(RoadDamage, "Pothole on Mill Road", "A deep pothole beside the crossing.", 51.5, -0.12, [Guid.NewGuid()], 10);

    private static async Task<(Guid Id, SaveReportRequest Request)> SaveDraftAsync(HttpClient client, SaveReportRequest? request = null)
    {
        var id = Guid.NewGuid();
        request ??= Draft();
        await ReadAsync(await client.PutAsJsonAsync($"/reports/{id}", request, Cancel));
        return (id, request);
    }

    private static async Task UploadAsync(HttpClient client, Guid reportId, Guid photoId) =>
        await ReadAsync(await client.PutAsync(PhotoUrl(reportId, photoId), new ByteArrayContent(Photo()), Cancel));

    private static async Task<ReportResponse> ReadAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ReportResponse>(Cancel))!;
    }

    private static string PhotoUrl(Guid reportId, Guid photoId) => $"/reports/{reportId}/photos/{photoId}";

    private static byte[] Photo(SKColor? color = null)
    {
        using var bitmap = new SKBitmap(80, 60);
        bitmap.Erase(color ?? SKColors.Red);
        using var data = bitmap.Encode(SKEncodedImageFormat.Jpeg, 90);
        return data.ToArray();
    }
}
