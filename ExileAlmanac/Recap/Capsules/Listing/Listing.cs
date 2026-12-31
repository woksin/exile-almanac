using ExileAlmanac.Atlas.Runs.Listing;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Market.Prices.Collecting;
using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Recap.Capsules.Opening;
using ExileAlmanac.Recap.Capsules.Sealing;
using ExileAlmanac.Vault.Worth.Listing;

namespace ExileAlmanac.Recap.Capsules.Listing;

/// <summary>A capsule with its note. Only the almanac itself reads this; the screen gets <see cref="TimeCapsule"/>.</summary>
/// <param name="Id">The capsule.</param>
/// <param name="Note">What the player wrote.</param>
/// <param name="Lock">What it waits for.</param>
/// <param name="SealedAt">When it was sealed.</param>
/// <param name="OpenedAt">When it was opened.</param>
[ReadModel]
public record SealedCapsule(CapsuleId Id, string Note, CapsuleLock Lock, DateTimeOffset SealedAt, DateTimeOffset? OpenedAt)
{
    public static SealedCapsule Reduce(CapsuleSealed capsule, SealedCapsule? current, EventContext context) =>
        new(Guid.Parse(context.EventSourceId.Value), capsule.Note, capsule.Lock, capsule.SealedAt, null);

    public static SealedCapsule? Reduce(CapsuleOpened opened, SealedCapsule? current) => current is null ? null : current with { OpenedAt = opened.OpenedAt };

    /// <summary>Gives when the thing it waits for happened. A price or level from before it was sealed does not count.</summary>
    /// <param name="visits">Everything played.</param>
    /// <param name="lists">The price lists.</param>
    /// <param name="now">The current time.</param>
    /// <returns>The moment, or null while it has to stay sealed.</returns>
    internal DateTimeOffset? ReadyAt(Visit[] visits, IEnumerable<PriceList> lists, DateTimeOffset now) => Lock.Key switch
    {
        CapsuleKey.Date => Lock.OpensAt <= now ? Lock.OpensAt : null,
        CapsuleKey.Level => visits.Where(visit => visit.Character == Lock.Character).SelectMany(visit => visit.Levels)
            .FirstOrDefault(gained => gained.Level >= Lock.Level && gained.At >= SealedAt)?.At,
        CapsuleKey.Price => Quotes.History(lists, Lock.League, Lock.ItemId).FirstOrDefault(point => point.At >= SealedAt && Lock.IsReachedBy(point.Divine))?.At,
        _ => null
    };
}

/// <summary>How things stood at one moment, worked out from what was recorded by then.</summary>
/// <param name="At">When.</param>
/// <param name="Character">The character the capsule is about, or the one last played.</param>
/// <param name="Level">Its level, or 0.</param>
/// <param name="PlayedSeconds">Time played in all.</param>
/// <param name="Maps">Maps opened in all.</param>
/// <param name="Deaths">Deaths in all.</param>
/// <param name="DivineInExalted">What a Divine Orb cost in Exalted Orbs, or 0.</param>
/// <param name="Price">The price of the item the capsule is about, or 0.</param>
/// <param name="VaultDivine">What the last count of the vault was worth, or 0.</param>
public record Moment(DateTimeOffset At, string Character, int Level, int PlayedSeconds, int Maps, int Deaths, double DivineInExalted, double Price, double VaultDivine)
{
    internal static int LevelOf(Visit[] visits, string character, DateTimeOffset at) =>
        visits.Where(visit => visit.Character == character).SelectMany(visit => visit.Levels).Where(gained => gained.At <= at).Select(gained => gained.Level).DefaultIfEmpty().Max();

    internal static Moment Take(DateTimeOffset at, CapsuleLock about, Visit[] visits, PriceList[] lists, IEnumerable<VaultLedger> ledgers)
    {
        Visit[] before = [.. visits.Where(visit => visit.EnteredAt <= at)];
        var character = about.Character.Length > 0 ? about.Character : before.LastOrDefault()?.Character ?? string.Empty;
        var counted = ledgers.FirstOrDefault(ledger => ledger.Id.Value == about.League)?.Counts.LastOrDefault(count => count.At <= at);
        return new(
            at, character, LevelOf(before, character, at),
            (int)before.Sum(visit => ((visit.LeftAt < at ? visit.LeftAt : at) - visit.EnteredAt).TotalSeconds),
            MapRun.Build(before, [], [], []).Count(), before.Sum(visit => visit.Deaths.Count(death => death <= at)),
            Quotes.At(Quotes.History(lists, about.League, Goods.Divine), at),
            about.ItemId.Length > 0 ? Quotes.At(Quotes.History(lists, about.League, about.ItemId), at) : 0,
            counted?.Items.Sum(item => item.Count * item.DivineEach) ?? 0);
    }
}

/// <summary>A capsule as the player may see it.</summary>
/// <param name="Id">The capsule.</param>
/// <param name="Lock">What it waits for.</param>
/// <param name="SealedAt">When it was sealed.</param>
/// <param name="ReadyAt">When what it waits for happened.</param>
/// <param name="OpenedAt">When it was opened.</param>
/// <param name="Note">What the player wrote; empty until it is opened.</param>
/// <param name="Then">How things stood when it was sealed.</param>
/// <param name="Now">How things stood when it was opened; until then, how they stand now.</param>
[ReadModel]
public record TimeCapsule(CapsuleId Id, CapsuleLock Lock, DateTimeOffset SealedAt, DateTimeOffset? ReadyAt, DateTimeOffset? OpenedAt, string Note, Moment Then, Moment Now)
{
    /// <summary>Every capsule: those ready to open, then those still sealed, then the opened ones, newest first.</summary>
    /// <param name="models">The read models.</param>
    /// <param name="clock">The clock.</param>
    /// <returns>The capsules, again after every change and every minute, since a date comes without an event.</returns>
    public static ISubject<IEnumerable<TimeCapsule>> MyCapsules(IReadModels models, TimeProvider clock) =>
        models.Observe<SealedCapsule>().CombineLatest(
            Timeline.Observe(models), models.Observe<PriceList>(), models.Observe<VaultLedger>(), Observable.Interval(TimeSpan.FromMinutes(1)).StartWith(0),
            (capsules, visits, lists, ledgers, _) => Build(capsules, visits, [.. lists], [.. ledgers], clock.GetUtcNow())).AsLiveQuery();

    internal static IEnumerable<TimeCapsule> Build(IEnumerable<SealedCapsule> capsules, Visit[] visits, PriceList[] lists, VaultLedger[] ledgers, DateTimeOffset now) =>
        [.. capsules.Select(capsule => new TimeCapsule(
                capsule.Id, capsule.Lock, capsule.SealedAt, capsule.ReadyAt(visits, lists, now), capsule.OpenedAt, capsule.OpenedAt is null ? string.Empty : capsule.Note,
                Moment.Take(capsule.SealedAt, capsule.Lock, visits, lists, ledgers), Moment.Take(capsule.OpenedAt ?? now, capsule.Lock, visits, lists, ledgers)))
            .OrderBy(capsule => capsule.OpenedAt is not null).ThenBy(capsule => capsule.ReadyAt is null).ThenByDescending(capsule => capsule.OpenedAt ?? capsule.SealedAt)];
}
