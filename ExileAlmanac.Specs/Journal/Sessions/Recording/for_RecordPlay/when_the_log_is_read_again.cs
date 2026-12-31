using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Listing;
using ExileAlmanac.Journal.Sessions.PassiveClicks;
using ExileAlmanac.Journal.Sessions.Recording;

namespace ExileAlmanac.Specs.Journal.Sessions.Recording.for_RecordPlay;

public class when_the_log_is_read_again : Specification
{
    static readonly DateTimeOffset _at = new(2026, 1, 2, 19, 0, 0, TimeSpan.Zero);
    static readonly PlaySessionId _id = PlaySessionId.For(_at);
    static readonly PassiveClick _pick = new(false, _at, "ranged31", "Careful Aim");
    static readonly PassiveClick _back = new(true, _at, "ranged31", "Careful Aim");
    object[] _events = [];

    void Because() => _events = [.. new RecordPlay(_id, _at, []) { PassiveClicks = [_pick, _back, _pick] }
        .Handle(new PlaySession(_id, _at, null, []), new SessionPassiveClicks(_id, [_pick, _back]))];

    [Fact] void should_only_record_the_click_that_is_new() => _events.ShouldContainOnly(new PassivePicked("ranged31", "Careful Aim", _at));
}
