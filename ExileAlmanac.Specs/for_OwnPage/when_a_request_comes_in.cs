using System.Net;

namespace ExileAlmanac.Specs.for_OwnPage;

public class when_a_request_comes_in
{
    [Theory]
    [InlineData("http://localhost:5210", "127.0.0.1", false, true)]
    [InlineData("http://localhost:5210", "::ffff:127.0.0.1", false, true)]
    [InlineData("http://localhost:5210", "172.18.0.1", true, true)]
    [InlineData("http://localhost:5210", "192.168.1.20", false, false)]
    [InlineData("https://elsewhere.example", "127.0.0.1", false, false)]
    [InlineData("https://elsewhere.example", "172.18.0.1", true, false)]
    [InlineData("null", "127.0.0.1", false, false)]
    [InlineData("", "127.0.0.1", false, false)]
    public void should_only_know_its_own_page(string origin, string from, bool inContainer, bool accepted) =>
        OwnPage.Sent(origin, "http://localhost:5210", IPAddress.Parse(from), inContainer).ShouldEqual(accepted);
}
