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
        if (!OwnPage.Sent(context.Request))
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

    static IResult Refused(string problem, int status) => Results.Json(new { problem }, statusCode: status);
}
