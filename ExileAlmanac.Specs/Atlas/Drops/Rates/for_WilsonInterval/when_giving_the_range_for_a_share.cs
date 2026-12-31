using ExileAlmanac.Atlas.Drops.Rates;

namespace ExileAlmanac.Specs.Atlas.Drops.Rates.for_WilsonInterval;

public class when_giving_the_range_for_a_share : Specification
{
    [Theory]
    [InlineData(10, 100, 0.0552, 0.1744)]
    [InlineData(1, 20, 0.0089, 0.2361)]
    [InlineData(0, 20, 0, 0.1611)]
    [InlineData(20, 20, 0.8389, 1)]
    void should_give_the_published_bounds(int hits, int tries, double low, double high)
    {
        var range = WilsonInterval.For(hits, tries);
        (Math.Round(range.Low, 4), Math.Round(range.High, 4)).ShouldEqual((low, high));
    }
}
