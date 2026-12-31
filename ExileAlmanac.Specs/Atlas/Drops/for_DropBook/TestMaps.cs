using ExileAlmanac.Atlas.Drops;
using ExileAlmanac.Atlas.Drops.Listing;
using ExileAlmanac.Journal.Areas;
using ExileAlmanac.Journal.Sessions;

namespace ExileAlmanac.Specs.Atlas.Drops.for_DropBook;

/// <summary>Made up maps, one an hour and each ten minutes long, with the instance as their number.</summary>
static class TestMaps
{
    public static readonly DateTimeOffset Start = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    public static DateTimeOffset At(double hour) => Start.AddHours(hour);

    public static Visit Visit(int number, AreaKind kind = AreaKind.Map) => new(
        PlaySessionId.For(Start), new($"{kind}Test", $"Test {kind}", 0, 80, kind), 80, number, At(number), At(number).AddMinutes(10), "Wayfarer", false, 80, [], [], []);

    public static DropLog Log(double from, double? to = null) =>
        new(DropLogId.ThisMachine.Value, to is null, [new("Everything", At(from), to is null ? null : At(to.Value))]);

    public static Drop Found(int map, string name, int count = 1) =>
        new(Guid.NewGuid(), "League", new(string.Empty, string.Empty, name, string.Empty, 0, count, []), $"MapTest:{map}", At(map));
}
