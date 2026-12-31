using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Vault.Savings.Listing;
using ExileAlmanac.Vault.Savings.Measuring;
using ExileAlmanac.Vault.Worth.Listing;

namespace ExileAlmanac.Specs.Vault.Savings.Measuring.for_SavingProgress;

public class when_working_out_the_time_left : Specification
{
    static readonly DateTimeOffset _at = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    // Two hours are played on each day, and every count is made at noon, so a stretch of one day has two hours.
    [Fact] void should_give_a_range_from_the_slowest_to_the_fastest() => Hours(10, 14, 22, 28).ShouldEqual(Range(18, 36));
    [Fact] void should_have_no_upper_end_when_a_stretch_did_not_grow() => Hours(10, 20, 20, 28).ShouldEqual(Range(14.4, null));
    [Fact] void should_not_promise_anything_when_nothing_grew() => Hours(40, 38, 34, 28).ShouldEqual(Range(null, null));
    [Fact] void should_not_guess_from_two_stretches() => Hours(10, 14, 28).ShouldEqual(Range(null, null));
    [Fact] void should_have_nothing_left_when_there_is_enough() => Hours(10, 40, 70, 100).ShouldEqual(Range(null, null));
    [Fact] void should_say_how_many_stretches_are_missing() => Progress(1, 10, 14, 28).Pace.Missing.ShouldEqual(1);

    // Counts six hours apart: only the first of each day has play before it. The other three wait for it, so their gains join the next stretch.
    [Fact] void should_join_counts_with_too_little_play_between_them() => Progress(0.25, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12).Pace.ShouldEqual(new SavingPace(3, 0, 0.5, 2));

    static (double? Low, double? High) Hours(params int[] counts) =>
        Progress(1, counts).Saved is { } saved ? (Rounded(saved.HoursLow), Rounded(saved.HoursHigh)) : default;

    static (double? Low, double? High) Range(double? low, double? high) => (low, high);

    static double? Rounded(double? value) => value is { } known ? Math.Round(known, 6) : null;

    // The target is 100, or whatever leaves 72 after a last count of 28.
    static SavingProgress Progress(double daysApart, params int[] counts) => SavingProgress.Measure(
        new(Guid.NewGuid(), "League", string.Empty, "A staff", 1, 100, [], null, SavingState.Underway, _at, null, null),
        new("League", [.. counts.Select((count, index) => new VaultCount(_at.AddDays(daysApart * index), [new("orb", "Orb", count, 1)]))]),
        [],
        [.. Enumerable.Range(0, 5).Select(day => Played(_at.AddDays(day).AddHours(1), 2))]);

    static Visit Played(DateTimeOffset from, double hours) => new(
        PlaySessionId.For(from), new("Trial", "Trial", 0, 1, AreaKind.Map), 1, 1, from, from.AddHours(hours), "Wayfarer", false, 1, [], [], []);
}
