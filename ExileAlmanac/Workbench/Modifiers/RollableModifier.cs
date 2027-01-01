using Cratis.Arc.Queries;

namespace ExileAlmanac.Workbench.Modifiers;

/// <summary>The best roll available now for a family, and the next item level that improves it.</summary>
[ReadModel]
public record RollableModifier(string Id, string Side, string Words, int Tier, int TierCount, int NextLevel, bool MayAlreadyBeOnItem)
{
    /// <summary>Searches the pool for a single side before sorting and paging it.</summary>
    public static ISubject<IEnumerable<RollableModifier>> ModifierFamilies(int baseId, int itemLevel, string side, string? present, string? possible, string? search, IQueryContextManager queries)
    {
        var catalog = ModifierCatalog.Current;
        var slots = new ModifierSlots(0, side == "prefix" ? 1 : 0, 0, side == "suffix" ? 1 : 0, string.Empty);
        var blocked = (present ?? string.Empty).Split('|', StringSplitOptions.RemoveEmptyEntries);
        var rows = catalog.Find(baseId) is { } equipment ? ModifierReader.Families(catalog.For(equipment), itemLevel, slots,
            blocked, blocked,
            (possible ?? string.Empty).Split('|', StringSplitOptions.RemoveEmptyEntries)) : [];
        var words = (search ?? string.Empty).Split(' ', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return Observable.Return<IEnumerable<RollableModifier>>(rows.Where(row => words.All(word => row.Words.Contains(word, StringComparison.OrdinalIgnoreCase))))
            .ApplyQueryContext(queries.Current);
    }
}
