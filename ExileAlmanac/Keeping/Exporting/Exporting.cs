using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Cratis.Arc;
using Cratis.Chronicle.EventSequences;
using Microsoft.Extensions.Options;

namespace ExileAlmanac.Keeping.Exporting;

/// <summary>The first line of an exported almanac.</summary>
/// <param name="Format">Always <see cref="AlmanacExport.Format"/>.</param>
/// <param name="Version">The version of the lines that follow.</param>
/// <param name="ExportedAt">When it was made.</param>
public record ExportHeader(string Format, int Version, DateTimeOffset ExportedAt);

/// <summary>One recorded event.</summary>
/// <param name="Sequence">Its place in the order things were recorded.</param>
/// <param name="Type">The kind of event.</param>
/// <param name="Generation">The generation of that kind.</param>
/// <param name="Source">What it is about, such as a session or a sale.</param>
/// <param name="RecordedAt">When it was recorded.</param>
/// <param name="Content">What happened.</param>
public record ExportedEvent(ulong Sequence, string Type, uint Generation, string Source, DateTimeOffset RecordedAt, object Content);

/// <summary>The last line, so a file that was cut short can be told from a whole one.</summary>
/// <param name="Events">How many events the file holds.</param>
public record ExportFooter(int Events);

/// <summary>Writes everything recorded as JSON Lines: a header, one line per event in the order recorded, and a footer.</summary>
public static class AlmanacExport
{
    /// <summary>Names the format in the header.</summary>
    public const string Format = "exile-almanac";

    /// <summary>The version of the format. Raise it when an older reader would misread a line.</summary>
    public const int Version = 1;

    const int PageSize = 200;

    /// <summary>Maps the download.</summary>
    /// <param name="app">The application.</param>
    public static void MapExport(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/keeping/export", async (IEventLog log, IOptions<ArcOptions> options, TimeProvider clock, HttpResponse response, CancellationToken cancellationToken) =>
        {
            var name = string.Create(CultureInfo.InvariantCulture, $"exile-almanac-{clock.GetLocalNow():yyyy-MM-dd}.jsonl");
            response.ContentType = "application/x-ndjson; charset=utf-8";
            response.Headers.ContentDisposition = $"attachment; filename=\"{name}\"";
            response.Headers.CacheControl = "no-store";
            await foreach (var line in Lines(log, options.Value.JsonSerializerOptions, clock.GetUtcNow(), cancellationToken))
                await response.WriteAsync(line + "\n", cancellationToken);
        });

    /// <summary>Gives the lines, reading the log a page at a time so a long history does not have to fit in memory.</summary>
    /// <param name="log">The event log.</param>
    /// <param name="options">How to write JSON.</param>
    /// <param name="now">The time to put in the header.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    /// <returns>The lines, without line ends.</returns>
    internal static async IAsyncEnumerable<string> Lines(IEventLog log, JsonSerializerOptions options, DateTimeOffset now, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var json = new JsonSerializerOptions(options) { WriteIndented = false };
        yield return JsonSerializer.Serialize(new ExportHeader(Format, Version, now), json);

        var events = 0;
        var page = await log.GetPage(EventSequencePageRequest.Forward(null, PageSize), cancellationToken);
        while (true)
        {
            foreach (var appended in page.Events)
            {
                var context = appended.Context;
                yield return JsonSerializer.Serialize(
                    new ExportedEvent(context.SequenceNumber.Value, context.EventType.Id.Value, context.EventType.Generation.Value, context.EventSourceId.Value, context.Occurred, appended.Content), json);
                events++;
            }
            if (!page.HasMore)
                break;
            page = await log.GetPage(EventSequencePageRequest.Forward(page.Next, PageSize), cancellationToken);
        }
        yield return JsonSerializer.Serialize(new ExportFooter(events), json);
    }
}
