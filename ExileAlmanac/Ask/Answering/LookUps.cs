using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.AI;
using ModelContextProtocol;

namespace ExileAlmanac.Ask.Answering;

/// <summary>One query behind an answer.</summary>
/// <param name="Name">The query's name.</param>
/// <param name="Page">The path of the page that shows the same figures.</param>
internal sealed record LookUp(string Name, string Page);

/// <summary>Keeps count of what one question looks up, and stops it from growing without end.</summary>
internal sealed class LookUps
{
    internal const int MostQueries = 20;

    // About 4,000 and 15,000 tokens of figures, so that a model on an ordinary machine can still read them.
    internal const int LongestResult = 16_000;
    internal const int LongestInAll = 60_000;

    // Indenting and escaped letters would use up the room meant for figures. This is read by a model, never put in HTML.
    static readonly JsonSerializerOptions _compact = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    readonly List<LookUp> _used = [];
    int _asked;
    int _length;

    /// <summary>The queries that gave an answer, each page once.</summary>
    internal IReadOnlyList<LookUp> Used => [.. _used.Distinct()];

    internal AITool Follow(AIFunction query) => new Followed(query, this);

    async Task<string> Read(string name, Func<Task<object?>> read)
    {
        if (++_asked > MostQueries || _length >= LongestInAll)
            return "No more queries for this question. Answer with what you have, and say what is missing.";
        try
        {
            if (await read() is not JsonElement result)
                return "The query gave nothing.";
            var text = JsonSerializer.Serialize(result, _compact);
            var room = Math.Min(LongestResult, LongestInAll - _length);
            if (text.Length > room)
                text = $"{text[..room]}\n[Cut here, the rest is missing. Ask for fewer rows with limit, or narrow the query.]";
            _length += text.Length;
            _used.Add(new(name, PageOf(result)));
            return text;
        }
        catch (McpException refused)
        {
            // Written for a model to read, by our own queries.
            return refused.Message;
        }
    }

    static string PageOf(JsonElement result) =>
        result.ValueKind == JsonValueKind.Object && result.TryGetProperty("link", out var link) && link.ValueKind == JsonValueKind.String &&
        Uri.TryCreate(link.GetString(), UriKind.Absolute, out var page) ? page.PathAndQuery : "/";

    sealed class Followed(AIFunction query, LookUps lookUps) : DelegatingAIFunction(query)
    {
        protected override async ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken) =>
            await lookUps.Read(Name, async () => await InnerFunction.InvokeAsync(arguments, cancellationToken));
    }
}
