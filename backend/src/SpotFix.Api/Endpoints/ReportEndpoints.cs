using System.Security.Claims;
using SpotFix.Application.Reports;
using SpotFix.Contracts;

namespace SpotFix.Api.Endpoints;

internal static class ReportEndpoints
{
    public static void MapReports(this IEndpointRouteBuilder app)
    {
        app.MapGet("/categories", (IReportService reports, CancellationToken cancel) => reports.GetCategoriesAsync(cancel));

        var group = app.MapGroup("/reports/{reportId:guid}");

        group.MapGet("", async (Guid reportId, ClaimsPrincipal user, IReportService reports, CancellationToken cancel) =>
            ToHttp(await reports.GetAsync(Id(user), reportId, cancel)));

        group.MapPut("", async (Guid reportId, SaveReportRequest request, ClaimsPrincipal user, IReportService reports, CancellationToken cancel) =>
            ToHttp(await reports.SaveDraftAsync(Id(user), reportId, request, cancel)));

        group.MapPost("/submit", async (Guid reportId, ClaimsPrincipal user, IReportService reports, CancellationToken cancel) =>
            ToHttp(await reports.SubmitAsync(Id(user), reportId, cancel)));

        group.MapPut("/photos/{photoId:guid}", async (
            Guid reportId, Guid photoId, HttpRequest request, ClaimsPrincipal user, IReportService reports, CancellationToken cancel) =>
            ToHttp(await reports.UploadPhotoAsync(Id(user), reportId, photoId, await ReadPhotoAsync(request, cancel), cancel)));

        group.MapGet("/photos/{photoId:guid}", async (
            Guid reportId, Guid photoId, HttpResponse response, ClaimsPrincipal user, IReportService reports, CancellationToken cancel) =>
        {
            if (await reports.OpenPhotoAsync(Id(user), reportId, photoId, cancel) is not { } photo) return Results.NotFound();
            response.Headers.CacheControl = "private, no-store";
            return Results.Stream(photo, "image/jpeg");
        });
    }

    /// <summary>The owner always comes from the signed-in user, never from the request.</summary>
    private static Guid Id(ClaimsPrincipal user) => Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static async Task<byte[]> ReadPhotoAsync(HttpRequest request, CancellationToken cancel)
    {
        // One byte over the limit is enough for the photo check to refuse it.
        var buffer = new byte[ReportLimits.PhotoMaxBytes + 1];
        var length = await request.Body.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, cancel);
        return buffer[..length];
    }

    private static IResult ToHttp(ReportResult result) => result.Error switch
    {
        ReportError.None => Results.Ok(result.Report),
        ReportError.NotFound => Problem(result, StatusCodes.Status404NotFound),
        ReportError.Conflict => Problem(result, StatusCodes.Status409Conflict),
        ReportError.LimitReached => Problem(result, StatusCodes.Status429TooManyRequests),
        _ => Problem(result, StatusCodes.Status400BadRequest),
    };

    private static IResult Problem(ReportResult result, int status) => Results.Problem(result.Message, statusCode: status);
}
