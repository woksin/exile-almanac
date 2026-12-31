using ExileAlmanac.Demo;
using ExileAlmanac.Journal.LogFile.Following;
using ExileAlmanac.Journal.LogFile.Reading;
using ExileAlmanac.Journal.LogFile.RecognisingDeaths;

namespace ExileAlmanac.Journal.LogFile.Importing;

/// <summary>What an imported log held.</summary>
/// <param name="Sessions">How many sessions it held.</param>
/// <param name="Entries">How many area loads, level-ups, deaths and rewards it held.</param>
/// <param name="Names">The names it mentions.</param>
public record ImportedLog(int Sessions, int Entries, MentionedName[] Names);

/// <summary>Takes in a whole log at once, for a log that is not on this machine.</summary>
public static class ImportEndpoint
{
    /// <summary>The largest log accepted.</summary>
    public const long MaximumBytes = 1L << 30;

    /// <summary>Maps the endpoint. The body is the file itself, streamed, so a long history does not have to fit in memory.</summary>
    /// <param name="app">The application.</param>
    public static void MapLogImport(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/journal/log-file/import", async (HttpRequest request, LogLibrary library, IReadModels models, DemoMode demo, CancellationToken cancellationToken) =>
        {
            // Any website can post plain text to this machine, so only take a log from the almanac's own pages.
            if (request.Headers.Origin.ToString() is { Length: > 0 } origin && (!Uri.TryCreate(origin, UriKind.Absolute, out var from) || from.Authority != request.Host.Value))
                return Results.StatusCode(StatusCodes.Status403Forbidden);

            if (demo.On)
                return Results.Text(DemoMode.Refusal, statusCode: StatusCodes.Status409Conflict);

            if (request.HttpContext.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit)
                limit.MaxRequestBodySize = MaximumBytes;

            var deathLine = await DeathLineChoice.Current(models);
            var reader = new LogReader(TimeZoneInfo.Local, deathLine?.Wording);
            using var body = new StreamReader(request.Body);
            while (await body.ReadLineAsync(cancellationToken) is { } line)
                reader.Read(line);

            await library.Import(reader, cancellationToken);
            return Results.Ok(new ImportedLog(reader.Sessions.Count, reader.Sessions.Sum(session => session.Entries.Count), [.. reader.Names]));
        });
}
