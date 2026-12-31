using System.Globalization;
using ExileAlmanac.Gear.Notebook;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Market.Prices.Listing;

namespace ExileAlmanac.Finding.Matching;

/// <summary>What kind of thing was found.</summary>
public enum FoundKind
{
    Unknown = 0,
    Character = 1,
    Area = 2,
    Goods = 3,
    Item = 4,
    Session = 5
}

/// <summary>Something of the player's own, or a priced good, that a typed text matches.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Key">
/// What its page is addressed by: the character's name, the goods id, the item's name or the session id.
/// For an area it is the latest session that went there.
/// </param>
/// <param name="Name">What to call it.</param>
/// <param name="Detail">A word more: the class, the price category, the base type. For an area, its <see cref="AreaKind"/>.</param>
[ReadModel]
public record FoundThing(FoundKind Kind, string Key, string Name, string Detail)
{
    // Shorter texts are part of nearly every date.
    const int ShortestDateText = 3;

    /// <summary>What a text finds, grouped by kind, at most a handful of each.</summary>
    /// <param name="models">The read models.</param>
    /// <param name="text">What was typed.</param>
    /// <param name="league">The league whose priced goods to look through.</param>
    /// <returns>The matches, again after every change.</returns>
    public static ISubject<IEnumerable<FoundThing>> MatchingThings(IReadModels models, string text = "", string league = "") =>
        Timeline.Observe(models)
            .CombineLatest(
                models.Observe<ClaimedCharacter>(),
                models.Observe<NotebookItem>(),
                models.Observe<PriceList>(),
                (visits, claims, items, prices) => (IEnumerable<FoundThing>)
                [
                    .. Characters(visits, claims, text),
                    .. Areas(visits, text),
                    .. Goods(prices, text, league),
                    .. Items(items, text),
                    .. Sessions(visits, text, DateTimeOffset.Now)
                ])
            .AsLiveQuery();

    static IEnumerable<FoundThing> Characters(Visit[] visits, IEnumerable<ClaimedCharacter> claims, string text) =>
        Ranking.Best(CharacterSummary.Summarize(visits, claims), text, character => [character.Id])
            .Select(character => new FoundThing(FoundKind.Character, character.Id, character.Id, character.Class));

    static IEnumerable<FoundThing> Areas(Visit[] visits, string text)
    {
        var latest = visits.OrderByDescending(visit => visit.EnteredAt).DistinctBy(visit => visit.Area.Name);
        return Ranking.Best(latest, text, visit => [visit.Area.Name])
            .Select(visit => new FoundThing(FoundKind.Area, visit.SessionId.Value.ToString(), visit.Area.Name, visit.Area.Kind.ToString()));
    }

    static IEnumerable<FoundThing> Goods(IEnumerable<PriceList> lists, string text, string league)
    {
        var goods = lists.Where(list => list.League == league)
            .SelectMany(list => list.Items.Select(item => (item.ItemId, item.Name, list.Category)))
            .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase);
        return Ranking.Best(goods, text, item => [item.Name])
            .Select(item => new FoundThing(FoundKind.Goods, item.ItemId, item.Name, item.Category));
    }

    static IEnumerable<FoundThing> Items(IEnumerable<NotebookItem> items, string text)
    {
        var kept = items.Where(item => !item.Discarded).OrderByDescending(item => item.KeptAt)
            .Select(item => (Name: item.Item.Name.Length > 0 ? item.Item.Name : item.Item.Base, item.Item.Base))
            .Distinct();
        return Ranking.Best(kept, text, item => [item.Name, item.Base])
            .Select(item => new FoundThing(FoundKind.Item, item.Name, item.Name, item.Base));
    }

    static IEnumerable<FoundThing> Sessions(Visit[] visits, string text, DateTimeOffset now)
    {
        if (text.Trim().Length < ShortestDateText)
            return [];

        var sessions = visits.GroupBy(visit => visit.SessionId.Value)
            .Select(session => (Id: session.Key, StartedAt: session.Min(visit => visit.EnteredAt).ToLocalTime()))
            .OrderByDescending(session => session.StartedAt);
        return Ranking.Best(sessions, text, session => DateWords(session.StartedAt, now.ToLocalTime()))
            .Select(session => new FoundThing(FoundKind.Session, session.Id.ToString(), Date(session.StartedAt), session.StartedAt.ToString("HH:mm", CultureInfo.InvariantCulture)));
    }

    static string Date(DateTimeOffset at) => at.ToString("dddd d MMMM yyyy", CultureInfo.InvariantCulture);

    static IEnumerable<string> DateWords(DateTimeOffset at, DateTimeOffset now)
    {
        yield return Date(at);
        if (at.Date == now.Date)
            yield return "today";
        else if (at.Date == now.Date.AddDays(-1))
            yield return "yesterday";
    }
}
