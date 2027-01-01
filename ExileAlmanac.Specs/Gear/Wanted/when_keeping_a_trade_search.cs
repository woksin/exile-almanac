using ExileAlmanac.Gear.Wanted;

namespace ExileAlmanac.Specs.Gear.Wanted;

public class when_keeping_a_trade_search : Specification
{
    [Theory]
    [InlineData("https://www.pathofexile.com/trade2/search/poe2/Standard/abc123", true)]
    [InlineData("https://de.pathofexile.com/trade2/search/poe2/Standard/abc123", true)]
    [InlineData("http://www.pathofexile.com/trade2/search/poe2/Standard/abc123", false)]
    [InlineData("https://www.pathofexile.com/trade/search/Standard/abc123", false)]
    [InlineData("https://www.pathofexile.com.example.org/trade2/search", false)]
    [InlineData("https://notpathofexile.com/trade2/search", false)]
    [InlineData("https://pathofexile.com@example.org/trade2/search", false)]
    [InlineData("javascript:alert(1)//pathofexile.com/trade2/", false)]
    void should_only_take_the_path_of_exile_2_trade_site(string link, bool taken) =>
        new WishDetailsValidator().Validate(new WishDetails("Ring", "Rings", "", [], null, "", TradeSearch: link)).IsValid.ShouldEqual(taken);
}
