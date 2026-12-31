using ExileAlmanac.Recap.LookingBack.Comparing;

namespace ExileAlmanac.Specs.Recap.LookingBack.Comparing.for_LookBack;

public class when_no_day_is_chosen : Specification
{
    static (int Recent, int Earlier) Split(int days)
    {
        var look = LookBack.Build(Evenings.WithTown(1, days, _ => 20), [], null, null).Single();
        return (look.RecentDays, look.EarlierDays);
    }

    [Theory]
    [InlineData(4, 4, 0)]
    [InlineData(24, 6, 18)]
    [InlineData(28, 10, 18)]
    [InlineData(60, 14, 46)]
    void should_keep_enough_earlier_play_to_compare_with(int days, int recent, int earlier) => Split(days).ShouldEqual((recent, earlier));
}
