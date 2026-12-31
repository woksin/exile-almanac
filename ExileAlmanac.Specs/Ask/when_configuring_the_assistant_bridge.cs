using ExileAlmanac.Mcp;

namespace ExileAlmanac.Specs.Ask;

public class when_configuring_the_assistant_bridge
{
    [Theory]
    [InlineData("http://localhost:5210", true)]
    [InlineData("http://127.0.0.1:5210", true)]
    [InlineData("https://[::1]:5210", true)]
    [InlineData("http://localhost.evil.test:5210", false)]
    [InlineData("http://localhost@elsewhere.test:5210", false)]
    [InlineData("http://192.0.2.1:5210", false)]
    [InlineData("http://[2001:db8::1]:5210", false)]
    [InlineData("http://[::ffff:192.0.2.1]:5210", false)]
    [InlineData("http://0.0.0.0:5210", false)]
    [InlineData("ftp://127.0.0.1:5210", false)]
    [InlineData("http://localhost:5210/other?x=1", false)]
    public void should_only_accept_a_loopback_http_origin(string address, bool accepted) =>
        LoopbackAddress.TryParse(address, out _).ShouldEqual(accepted);
}
