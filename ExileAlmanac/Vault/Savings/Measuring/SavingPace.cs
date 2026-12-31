using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Vault.Worth.Listing;

namespace ExileAlmanac.Vault.Savings.Measuring;

/// <summary>What the player gained per hour played, as a range over their own stretches between counts. Price moves are left out.</summary>
/// <param name="Stretches">How many stretches it is based on.</param>
/// <param name="Missing">How many more are needed before a range is given.</param>
/// <param name="Low">The slow end in Divine Orbs per hour, or nothing while stretches are missing. Below zero when the vault shrank.</param>
/// <param name="High">The fast end.</param>
public record SavingPace(int Stretches, int Missing, double? Low, double? High)
{
    const int Needed = 3;

    // Older stretches say little about the pace now.
    const int Latest = 10;

    // Two counts minutes apart would give a wild number, so a stretch goes on until the first count after this much play.
    const double ShortestHours = 1;

    /// <summary>Works the pace out from the counts and the play between them.</summary>
    /// <param name="counts">The counts, oldest first.</param>
    /// <param name="visits">Every visit; the log does not say which league it was in.</param>
    /// <returns>The pace.</returns>
    internal static SavingPace From(WorthPoint[] counts, Visit[] visits)
    {
        var perHour = new List<double>();
        double hours = 0, earned = 0;
        foreach (var (from, to) in counts.Zip(counts.Skip(1)))
        {
            hours += HoursPlayed(visits, from.At, to.At);
            earned += to.FromItems;
            if (hours < ShortestHours)
                continue;
            perHour.Add(earned / hours);
            (hours, earned) = (0, 0);
        }

        // The middle half, which with fewer than five stretches is all of them.
        double[] latest = [.. perHour.TakeLast(Latest).Order()];
        var cut = (latest.Length - 1) / 4;
        return latest.Length < Needed
            ? new(latest.Length, Needed - latest.Length, null, null)
            : new(latest.Length, 0, latest[cut], latest[^(cut + 1)]);
    }

    /// <summary>Adds up the play between two moments.</summary>
    /// <param name="visits">The visits.</param>
    /// <param name="from">The first moment.</param>
    /// <param name="to">The last.</param>
    /// <returns>The hours.</returns>
    internal static double HoursPlayed(Visit[] visits, DateTimeOffset from, DateTimeOffset to) =>
        visits.Where(visit => visit.LeftAt > from && visit.EnteredAt < to)
            .Sum(visit => ((visit.LeftAt < to ? visit.LeftAt : to) - (visit.EnteredAt > from ? visit.EnteredAt : from)).TotalHours);
}
