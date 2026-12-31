using System.Net;
using ExileAlmanac.Mcp;
using Microsoft.AspNetCore.Mvc;

namespace ExileAlmanac.Ask.Answering;

/// <summary>Only the almanac's own page can put a question to the model. Nothing is recorded.</summary>
internal static class AskEndpoint
{
    const int LongestQuestion = 2000;

    /// <summary>The question, as the page sends it.</summary>
    /// <param name="Text">The player's words.</param>
    internal sealed record Question(string? Text);

    // The question must be JSON, which a page elsewhere cannot send without asking first, and nobody here says yes.
    // AllowedHosts turns away a foreign name that was pointed at this machine.
    internal static void MapAsk(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/ask/answer", Reply).WithMetadata(new RequestSizeLimitAttribute(32 * 1024));

    static async Task<IResult> Reply(HttpContext context, Question question, IConfiguration configuration, TimeProvider clock)
    {
        var inContainer = configuration.GetValue("DOTNET_RUNNING_IN_CONTAINER", false);
        if (!IsOwnPage(context.Request.Headers.Origin.ToString(), $"{context.Request.Scheme}://{context.Request.Host}", context.Connection.RemoteIpAddress, inContainer))
            return Results.StatusCode(StatusCodes.Status403Forbidden);

        context.Response.Headers.CacheControl = "no-store";
        var text = question.Text?.Trim() ?? string.Empty;
        if (text.Length is 0 or > LongestQuestion)
            return Refused($"Write a question of at most {LongestQuestion} characters.", StatusCodes.Status400BadRequest);
        var chosen = ChosenModel.In(configuration);
        if (chosen.TryGetError(out var problem))
            return Refused(problem.Length > 0 ? problem : "No model is set up.", StatusCodes.Status409Conflict);
        if (!LoopbackAddress.TryParse($"{context.Request.Scheme}://localhost:{context.Connection.LocalPort}", out var self))
            return Refused("The almanac could not find its own address.", StatusCodes.Status503ServiceUnavailable);

        var model = chosen.GetResult();
        using var almanac = new AlmanacQueries(self);
        using var handler = AskingModel.Handler(model);
        try
        {
            var result = await new AskingModel(model, clock, handler).Ask(text, AlmanacTools.ReadOnly(AlmanacTools.Groups(almanac)), context.RequestAborted);
            return result.TryGetError(out var failure) ? Refused(failure, StatusCodes.Status502BadGateway) : Results.Ok(result.GetResult());
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // The player pressed Stop or left the page.
            return Results.Empty;
        }
    }

    /// <summary>Whether a request came from a page the almanac itself served to this machine.</summary>
    /// <param name="origin">The page's origin. A browser always sends it with a question.</param>
    /// <param name="own">The almanac's own origin.</param>
    /// <param name="from">Where the connection came from.</param>
    /// <param name="inContainer">In a container this machine's browser arrives through a gateway, so its address says nothing.</param>
    /// <returns>True when it did.</returns>
    internal static bool IsOwnPage(string origin, string own, IPAddress? from, bool inContainer) =>
        string.Equals(origin, own, StringComparison.OrdinalIgnoreCase) &&
        (inContainer || (from is not null && IPAddress.IsLoopback(from.IsIPv4MappedToIPv6 ? from.MapToIPv4() : from)));

    static IResult Refused(string problem, int status) => Results.Json(new { problem }, statusCode: status);
}
