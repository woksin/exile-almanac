using Cratis.Arc;
using ExileAlmanac.Demo;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;

namespace ExileAlmanac.Keeping.Restoring;

/// <summary>Keeps just the last checked upload in memory, and accepts its confirmation once.</summary>
internal sealed class ReviewedExport(TimeProvider clock)
{
    readonly Lock _lock = new();
    (Guid Token, CheckedExport File, DateTimeOffset Until)? _pending;

    internal Guid Hold(CheckedExport file)
    {
        lock (_lock)
        {
            var token = Guid.NewGuid();
            _pending = (token, file, clock.GetUtcNow().AddMinutes(10));
            return token;
        }
    }

    internal CheckedExport? Take(Guid token)
    {
        lock (_lock)
        {
            if (_pending is not { } pending)
                return null;
            if (clock.GetUtcNow() >= pending.Until)
            {
                _pending = null;
                return null;
            }
            if (pending.Token != token)
                return null;
            _pending = null;
            return pending.File;
        }
    }
}

/// <summary>Only the almanac's own pages can send an export for review or confirm it.</summary>
// Neither the upload's media type nor the confirmation header can be sent by a cross-site form or simple fetch.
internal static class RestoreEndpoint
{
    const string ExportContentType = "application/x-ndjson";
    const string ReviewHeader = "X-Almanac-Review";

    internal static void MapRestore(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/keeping/review", Review);
        app.MapPost("/api/keeping/restore", Confirm);
    }

    static async Task<IResult> Review(HttpRequest request, RestoreAlmanac restore, ReviewedExport reviewed, DemoMode demo, IOptions<ArcOptions> options, CancellationToken cancellationToken)
    {
        if (!OwnPage.Sent(request) || !string.Equals(request.ContentType, ExportContentType, StringComparison.OrdinalIgnoreCase))
            return Results.StatusCode(StatusCodes.Status403Forbidden);

        request.HttpContext.Response.Headers.CacheControl = "no-store";
        if (demo.On)
            return Refused(new(RestoreRefusal.NotNew, DemoMode.Refusal));
        if (request.ContentLength > ReadingExport.MaximumUploadBytes)
            return Refused(ReadingExport.UploadLimit);
        if (request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit)
            limit.MaxRequestBodySize = ReadingExport.MaximumUploadBytes;

        var result = await ReadingExport.Read(request.Body, restore.KnownTypes, options.Value.JsonSerializerOptions, cancellationToken);
        if (result.TryGetError(out var refusal))
            return Refused(refusal);
        var file = result.GetResult();
        if (!await restore.IsNew(cancellationToken))
            return Results.Ok(new { file.Preview, refusal = RestoreAlmanac.NotNew.Reason, needsNewAlmanac = true });
        return Results.Ok(new { file.Preview, token = file.Preview.ToRestore == 0 ? (Guid?)null : reviewed.Hold(file) });
    }

    static async Task<IResult> Confirm(HttpRequest request, RestoreAlmanac restore, ReviewedExport reviewed, CancellationToken cancellationToken)
    {
        if (!OwnPage.Sent(request) || !Guid.TryParse(request.Headers[ReviewHeader].ToString(), out var token))
            return Results.StatusCode(StatusCodes.Status403Forbidden);

        request.HttpContext.Response.Headers.CacheControl = "no-store";
        if (reviewed.Take(token) is not { } file)
            return Refused(new(RestoreRefusal.Expired, "This preview is no longer current. Read the export again."));
        var result = await restore.Restore(file, cancellationToken);
        return result.TryGetError(out var refusal) ? Refused(refusal) : Results.Ok(new { restored = result.GetResult() });
    }

    static IResult Refused(RestoreError refusal) => Results.Json(new { refusal = refusal.Reason, needsNewAlmanac = refusal.Kind is RestoreRefusal.NotNew or RestoreRefusal.StoppedPartway }, statusCode: refusal.Kind switch
    {
        RestoreRefusal.TooLarge => StatusCodes.Status413PayloadTooLarge,
        RestoreRefusal.NotNew or RestoreRefusal.Expired => StatusCodes.Status409Conflict,
        RestoreRefusal.NotSaved or RestoreRefusal.StoppedPartway => StatusCodes.Status503ServiceUnavailable,
        _ => StatusCodes.Status400BadRequest
    });
}
