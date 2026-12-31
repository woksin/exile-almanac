using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Deaths.Patterns;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Journal.Deaths.Patterns.for_DeathPattern;

public class when_comparing_rates : Specification
{
    static readonly DateTimeOffset _start = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    static readonly Area _swamp = new("G1_1", "Swamp", 1, 10, AreaKind.Campaign);
    static readonly Area _plain = new("G1_2", "Plain", 1, 10, AreaKind.Campaign);
    static readonly Area _town = new("G1_town", "Town", 1, 1, AreaKind.Town);
    Dictionary<string, DeathPattern> _patterns = null!;
    DeathPattern[] _few = null!;

    void Because()
    {
        // Eight evenings, each with an hour in the swamp, a night left standing in the plain and time in town.
        Visit[] visits = [.. Enumerable.Range(0, 8).SelectMany(day => new[]
        {
            Stay(day, _swamp, 0, 60, [30, 45]),
            Stay(day, _town, 60, 120, []),
            Stay(day, _plain, 120, 600, [150])
        })];
        _patterns = DeathPattern.Build(visits).ToDictionary(pattern => pattern.Id);
        _few = [.. DeathPattern.Build(visits[..9])];
    }

    static Visit Stay(int day, Area area, int from, int to, int[] deaths) => new(
        PlaySessionId.For(_start.AddDays(day)), area, 10, 1, _start.AddDays(day).AddMinutes(from), _start.AddDays(day).AddMinutes(to), "Wayfarer", false, 10,
        [.. deaths.Select(minute => _start.AddDays(day).AddMinutes(minute))], [], []);

    DeathCondition Condition(string pattern, string name) => _patterns[pattern].Conditions.Single(condition => condition.Name == name);

    [Fact] void should_stop_counting_an_hour_after_the_last_sign_of_life() => Math.Round(Condition("area", "Plain").Hours, 3).ShouldEqual(12d);
    [Fact] void should_leave_out_town() => _patterns["session"].Conditions.Select(condition => condition.Name).ShouldEqual(["First hour", "Third hour", "Fourth hour and later"]);
    [Fact] void should_only_name_a_difference_chance_would_rarely_give() => _patterns["session"].Conditions.Select(condition => condition.Difference).ShouldEqual([RateDifference.MoreOften, RateDifference.NotClear, RateDifference.LessOften]);
    [Fact] void should_hide_a_question_with_one_answer() => _patterns["level"].EnoughData.ShouldBeFalse();
    [Fact] void should_hide_everything_with_too_few_deaths() => _few.Any(pattern => pattern.EnoughData).ShouldBeFalse();
}
