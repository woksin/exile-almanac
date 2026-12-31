using Cratis.Arc.Chronicle.Testing.Commands;
using Cratis.Arc.Testing.Commands;
using ExileAlmanac.Market.Watches;
using ExileAlmanac.Market.Watches.Reaching;
using ExileAlmanac.Market.Watches.Setting;

namespace ExileAlmanac.Specs.Market.Watches.Reaching.for_RecordPriceReached;

public class when_it_was_reached_before : Specification
{
    static readonly DateTimeOffset _at = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    readonly PriceWatchId _watch = Guid.NewGuid();
    readonly CommandScenario<RecordPriceReached> _scenario = new();

    void Establish() => _scenario.Given.ForEventSource(_watch).Events(
        new PriceWatchSet("League", "orb", "Orb", PriceDirection.AtMost, 10), new PriceTargetReached(9, _at));

    async Task Because() => await _scenario.Execute(new(_watch, 8, _at.AddHours(1)));

    void Destroy() => _scenario.Dispose();

    [Fact] Task should_not_record_it_again() => _scenario.ShouldNotHaveAppendedEvents();
}
