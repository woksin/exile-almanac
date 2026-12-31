using System.Net;
using ExileAlmanac.Ask.Answering;
using Microsoft.Extensions.Configuration;

namespace ExileAlmanac.Specs.Ask.for_ChosenModel;

public class when_reading_the_settings
{
    [Theory]
    [InlineData("http://localhost:11434/v1", true)]
    [InlineData("http://127.0.0.1:1234/v1", true)]
    [InlineData("http://[::1]:1234/v1", true)]
    [InlineData("http://host.docker.internal:11434/v1", true)]
    [InlineData("https://api.example.com/v1", false)]
    [InlineData("http://localhost.example.com/v1", false)]
    [InlineData("http://192.168.1.20:11434/v1", false)]
    public void should_only_say_it_stays_when_the_address_is_this_machine(string endpoint, bool stays)
    {
        var shown = Shown(endpoint, "small");
        shown.Destination.Contains("stays on this machine").ShouldEqual(stays);
        shown.Destination.ShouldContain(new Uri(endpoint).Authority);
    }

    [Fact] public void should_not_say_it_stays_for_a_cloud_model() => Shown("http://localhost:11434/v1", "large:120b-cloud").Destination.ShouldNotContain("stays on this machine");

    [Theory]
    [InlineData("", "", false)]
    [InlineData("http://localhost:11434/v1", "", true)]
    [InlineData("", "small", true)]
    [InlineData("localhost:11434", "small", true)]
    [InlineData("https://me:hunter2@example.com/v1", "small", true)]
    public void should_be_off_without_usable_settings(string endpoint, string name, bool problem)
    {
        var shown = Shown(endpoint, name);
        shown.Name.ShouldEqual(string.Empty);
        (shown.Problem.Length > 0).ShouldEqual(problem);
        shown.Problem.ShouldNotContain("hunter2");
    }

    [Fact] public void should_never_show_the_key() => Shown("https://api.example.com/v1", "small").ToString().ShouldNotContain("not-a-real-key");

    [Theory]
    [InlineData("http://localhost:5210", "127.0.0.1", false, true)]
    [InlineData("http://localhost:5210", "::ffff:127.0.0.1", false, true)]
    [InlineData("http://localhost:5210", "172.18.0.1", true, true)]
    [InlineData("http://localhost:5210", "192.168.1.20", false, false)]
    [InlineData("https://elsewhere.example", "127.0.0.1", false, false)]
    [InlineData("https://elsewhere.example", "172.18.0.1", true, false)]
    [InlineData("null", "127.0.0.1", false, false)]
    [InlineData("", "127.0.0.1", false, false)]
    public void should_only_take_questions_from_its_own_page(string origin, string from, bool inContainer, bool accepted) =>
        AskEndpoint.IsOwnPage(origin, "http://localhost:5210", IPAddress.Parse(from), inContainer).ShouldEqual(accepted);

    static ModelInUse Shown(string endpoint, string name) => ModelInUse.FindModelInUse(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Ask:Endpoint"] = endpoint,
        ["Ask:Model"] = name,
        ["Ask:Key"] = "not-a-real-key"
    }).Build());
}
