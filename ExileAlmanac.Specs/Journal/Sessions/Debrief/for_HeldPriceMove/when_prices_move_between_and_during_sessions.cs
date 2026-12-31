using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Debrief;
using ExileAlmanac.Market.Prices.Listing;

namespace ExileAlmanac.Specs.Journal.Sessions.Debrief.for_HeldPriceMove;

public class when_prices_move_between_and_during_sessions : Specification
{
    static readonly DateTimeOffset _start = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    HeldPriceMove[] _moves = [];

    void Because() => _moves = HeldPriceMove.During(
        [Stay(0, 10), Stay(40, 60)],
        [new("league|currency", "league", "currency",
        [
            new("orb", "Orb", 20, 1, [Point(-1, 2), Point(5, 3), Point(20, 20)], []),
            new("gem", "Gem", 10, 1, [Point(-1, 1), Point(45, 10)], []),
            new("rune", "Rune", 2, 1, [Point(8, 2)], [])
        ])],
        [
            new(_start.AddHours(-1), [new("orb", "Orb", 2, 2), new("gem", "Gem", 1, 1), new("rune", "Rune", 1, 1)]),
            new(_start.AddMinutes(30), [new("orb", "Orb", 2, 20), new("gem", "Gem", 0, 1), new("rune", "Rune", 1, 2)])
        ]);

    [Fact] void should_only_report_the_move_with_a_baseline_while_playing_and_holding_the_item() =>
        _moves.ShouldEqual([new HeldPriceMove("orb", "Orb", _start.AddMinutes(5), 2, 3)]);

    static Visit Stay(int entered, int left) => new(
        new(Guid.NewGuid()), AreaCatalog.Find("MapDemo"), 70, 1, _start.AddMinutes(entered), _start.AddMinutes(left), "Wayfarer", false, 0, [], [], []);

    static PricePoint Point(int minute, double divine) => new(_start.AddMinutes(minute), divine);
}
