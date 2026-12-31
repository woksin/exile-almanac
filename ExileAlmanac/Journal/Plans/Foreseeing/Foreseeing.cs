using System.Text.Json;
using ExileAlmanac.Atlas.Bests;
using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Atlas.Strategies.Listing;
using ExileAlmanac.Journal.Plans.Planning;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Journal.Plans.Foreseeing;

/// <summary>Whether a plan that is still being written fits.</summary>
/// <param name="Id">Always the same: there is one plan being written.</param>
/// <param name="Outlook">The answer.</param>
[ReadModel]
public record PlanPreview(string Id, PlanOutlook Outlook)
{
    static readonly JsonSerializerOptions _json = new(JsonSerializerDefaults.Web);

    /// <summary>Judges a plan before it is made, with the same rules as afterwards.</summary>
    /// <param name="minutes">How long the player has.</param>
    /// <param name="steps">The steps as JSON, because a query argument is a single value.</param>
    /// <param name="models">The read models.</param>
    /// <returns>The preview, again after every change; nothing when the steps cannot be read.</returns>
    public static ISubject<IEnumerable<PlanPreview>> PreviewOfPlan(int minutes, string steps, IReadModels models)
    {
        var wanted = Read(steps);
        return Timeline.Observe(models).CombineLatest(models.Observe<RunNote>(), models.Observe<Strategy>(), models.Observe<TimeMark>(), (visits, notes, strategies, marks) =>
            wanted.Length == 0 ? (IEnumerable<PlanPreview>)[] : [new("preview", PlanOutlook.Of(minutes, wanted, visits, [.. MapRun.Build(visits, notes, strategies, marks)]))]).AsLiveQuery();
    }

    static PlannedStep[] Read(string steps)
    {
        try
        {
            return [.. (JsonSerializer.Deserialize<PlannedStep[]>(steps ?? "[]", _json) ?? []).Where(step => step is not null).Take(12).Select(step => step with { Number = Math.Clamp(step.Number, 0, 200) })];
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
