using ExileAlmanac.Campaign.Levelling.Guiding;
using ExileAlmanac.Campaign.Rewards;
using ExileAlmanac.Campaign.Rewards.Checking;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Journal.LogFile.Reading;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Listing;

namespace ExileAlmanac.Specs.Campaign.Rewards.for_RewardChecklist;

public class when_points_and_old_reward_lines_appear : Specification
{
    const string Current = "Wayfarer";
    const string Earlier = "Trailfinder";
    const string Points = ": You have received 2 Passive Skill Points.";
    const string WeaponPoints = ": You have received 2 Weapon Set Passive Skill Points.";
    RewardHistory _history = null!;
    RewardChecklist _list = null!;
    RewardChecklist _ticked = null!;
    LevellingGuide _guide = null!;

    void Because()
    {
        var earlier = Read(10, Earlier, Area("G1_11"), Area("G1_12"), Area("G1_13_1"), Area("G1_15"));
        var current = Read(11, Current, Area("G1_2"), ": Wayfarer has received 10 cold resistance.", Area("G1_13_1"),
            Area("G1_11"), Area("G1_town"), Points, WeaponPoints, Points, WeaponPoints, Points, WeaponPoints,
            ": Wayfarer has received 10 to Spirit.", Area("G1_12"));
        _history = RewardHistory.Read([earlier, current], [new(Earlier, false), new(Current, false), new("Not playing", true)]);
        var checklists = RewardPlay.Check(_history, []);
        _list = checklists[0];
        _ticked = RewardPlay.Check(_history, [new(Current, [new("unas-lute", ""), new("tasalio", "+5% to Cold Resistance")])])[0];
        _guide = LevellingGuide.Build(_history.Visits, [], checklists).Single();
    }

    [Fact] void should_show_the_character_played_last_first() => _list.Id.ShouldEqual(Current);

    [Fact]
    void should_fit_town_points_to_the_first_open_area_and_count_each_pair_once()
    {
        var first = _list.Rows.Single(row => row.Id == "unas-lute");
        var second = _list.Rows.Single(row => row.Id == "crowbell");
        first.State.ShouldEqual(RewardState.Taken);
        second.State.ShouldEqual(RewardState.Taken);
        (first.ReceivedAt < second.ReceivedAt).ShouldBeTrue();
        first.SessionId.ShouldEqual(_history.Sessions[1].Id.Value);
        _list.Totals.Single(total => total.Name == "Passive points").ShouldEqual(new("Passive points", "", 4, 20));
    }

    [Fact] void should_keep_notices_it_cannot_place() => _list.Unplaced.Select(notice => notice.Text).ShouldEqual(["2 Passive Skill Points", "10 to Spirit"]);

    [Fact]
    void should_match_old_text_without_requiring_case_percent_or_to()
    {
        var row = _list.Rows.Single(row => row.Id == "beira");
        row.State.ShouldEqual(RewardState.Taken);
        row.Guessed.ShouldBeFalse();
        row.SessionId.ShouldEqual(_history.Sessions[1].Id.Value);
    }

    [Fact]
    void should_prefer_a_tick_without_moving_the_guess_to_another_row()
    {
        var row = _ticked.Rows.Single(row => row.Id == "unas-lute");
        row.Ticked.ShouldBeTrue();
        row.Guessed.ShouldBeFalse();
        _ticked.Unplaced.ShouldEqual(_list.Unplaced);
    }

    [Fact] void should_use_only_ticks_for_the_resistance_form() => _ticked.Resistances.ShouldEqual(new(0, 5, 0, 0));

    [Fact]
    void should_show_open_rewards_along_the_route_even_if_the_earlier_character_did_not_get_them() =>
        _guide.Routes.Single().Areas.SelectMany(area => area.OpenRewards).Select(reward => reward.Id).ShouldEqual(["king-in-the-mists", "candlemass"]);

    [Fact]
    void should_tell_a_visit_apart_from_an_area_not_entered() => _list.Rows.Where(row => row.Id is "king-in-the-mists" or "candlemass")
        .Select(row => row.State).ShouldEqual([RewardState.Visited, RewardState.NotVisited]);

    static string Area(string code) => $"Generating level 10 area \"{code}\" with seed 42";

    static PlaySession Read(int day, string character, params string[] lines)
    {
        var reader = new LogReader(TimeZoneInfo.Utc);
        var start = $"2026/12/{day} 20:00:";
        const string prefix = " 12 2caa1afc [INFO Client 17128] ";
        reader.Read(start + "00 ***** LOG FILE OPENING *****");
        reader.Read(start + "01" + prefix + $": {character} (Witch) is now level 8");
        for (var index = 0; index < lines.Length; index++)
            reader.Read(start + $"{index + 2:00}" + prefix + lines[index]);
        var session = reader.Sessions.Single();
        return new(PlaySessionId.For(session.StartedAt), session.StartedAt, session.LastSeenAt, [.. session.Entries]);
    }
}
