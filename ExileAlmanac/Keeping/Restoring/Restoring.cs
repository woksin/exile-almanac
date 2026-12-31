using System.Globalization;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.EventSequences.Concurrency;

namespace ExileAlmanac.Keeping.Restoring;

/// <summary>Distinguishes historical events brought back from actions taken now.</summary>
internal static class RestoredHistory
{
    const string Tag = "almanac-restored-history:";

    internal static string At(DateTimeOffset now) => Tag + now.ToString("O", CultureInfo.InvariantCulture);

    internal static DateTimeOffset? When(EventContext context)
    {
        foreach (var tag in context.Tags)
        {
            if (tag.Value.StartsWith(Tag, StringComparison.Ordinal) &&
                DateTimeOffset.TryParseExact(tag.Value.AsSpan(Tag.Length), "O", CultureInfo.InvariantCulture, DateTimeStyles.None, out var restoredAt))
                return restoredAt;
        }
        return null;
    }

    internal static bool Contains(EventContext context) => When(context) is not null;
}

/// <summary>Checks the target and saves the reviewed player events in their order.</summary>
internal sealed class RestoreAlmanac(IEventLog log, IEventTypes types, TimeProvider clock)
{
    internal static readonly RestoreError NotNew = new(RestoreRefusal.NotNew, "The almanac must be new. Restoring here would double up your history. See Start over below.");

    internal IReadOnlyDictionary<(string Id, uint Generation), Type> KnownTypes => types.AllClrTypes
        .Where(type => type.Assembly == typeof(RestoreAlmanac).Assembly)
        .ToDictionary(type =>
        {
            var registered = types.GetEventTypeFor(type);
            return (registered.Id.Value, registered.Generation.Value);
        });

    internal async Task<bool> IsNew(CancellationToken cancellationToken)
    {
        var tail = await log.GetTailSequenceNumberWithCancellation(cancellationToken);
        if (tail.IsUnavailable)
            return true;

        // Read up to a fixed tail so a running collector cannot keep the check going indefinitely.
        var allowed = AutomaticTypes();
        if (allowed.Length == 0)
            return false;
        var playerTypes = PlayerTypes(allowed);
        if (playerTypes.Length == 0 || !(await log.GetTailSequenceNumberWithCancellation(cancellationToken, filterEventTypes: playerTypes)).IsUnavailable)
            return false;

        var request = EventSequencePageRequest.Forward(null, 100) with { Until = tail };
        while (true)
        {
            var page = await log.GetPage(request, cancellationToken);
            if (page.Events.Any(entry => !allowed.Any(type => type.Id == entry.Context.EventType.Id)))
                return false;
            if (!page.HasMore)
                return true;
            request = request with { From = page.Next };
        }
    }

    internal async Task<Result<int, RestoreError>> Restore(CheckedExport file, CancellationToken cancellationToken)
    {
        if (!await IsNew(cancellationToken))
            return NotNew;
        return await AppendPlayerHistory(file, cancellationToken);
    }

    // The check above provides the early refusal. This guard also covers a player write racing the append.
    internal async Task<Result<int, RestoreError>> AppendPlayerHistory(CheckedExport file, CancellationToken cancellationToken)
    {
        var playerTypes = PlayerTypes(AutomaticTypes());
        if (playerTypes.Length == 0)
            return new RestoreError(RestoreRefusal.NotSaved, "The almanac could not check the types for this restore.");

        // The label names the guard, not its scope. With no source filter it covers every source in the log.
        var guards = new Dictionary<EventSourceId, ConcurrencyScope>
        {
            ["almanac-restore"] = new ConcurrencyScopeBuilder().WithEventTypes(playerTypes).ExpectingNoMatchingEvent().Build()
        };
        var tag = RestoredHistory.At(clock.GetUtcNow());
        var restored = 0;
        foreach (var batch in file.Batches)
        {
            // Once the first batch is in, the rest follows even if the page is closed: half a history is worse than a slow answer.
            if (restored == 0)
                cancellationToken.ThrowIfCancellationRequested();
            var result = restored == 0
                ? await log.AppendMany(batch, tags: [tag], concurrencyScopes: guards)
                : await log.AppendMany(batch, tags: [tag]);
            if (restored == 0 && result.HasConcurrencyViolations)
                return NotNew;
            // Chronicle also adds per-source default scopes. The response's ConcurrencyCheckPerformed means
            // every scope was checked, not that our explicit absence guard was checked (covered by the racing-write spec).
            if (!result.IsSuccess || result.SequenceNumbers.Count() != batch.Count)
            {
                return restored == 0
                    ? new RestoreError(RestoreRefusal.NotSaved, "Chronicle did not confirm the restore. Check your almanac before trying again.")
                    : new RestoreError(RestoreRefusal.StoppedPartway, $"The restore stopped after {restored} of {file.Preview.ToRestore} events. Start over with a new almanac and restore the export again.");
            }
            restored += batch.Count;
        }
        return restored;
    }

    EventType[] AutomaticTypes() => [.. types.AllClrTypes.Where(ReadingExport.IsAutomatic).Select(types.GetEventTypeFor)];

    EventType[] PlayerTypes(EventType[] allowed) => [.. types.All.Where(type => !allowed.Any(automatic => automatic.Id == type.Id)).DistinctBy(type => type.Id)];
}
