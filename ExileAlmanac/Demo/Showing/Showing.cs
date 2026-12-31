namespace ExileAlmanac.Demo.Showing;

/// <summary>Whether the play on the screen is invented.</summary>
/// <param name="Invented">Whether it is.</param>
[ReadModel]
public record ShownPlay(bool Invented)
{
    /// <summary>What is shown. It cannot change while the almanac runs.</summary>
    /// <param name="demo">The demo mode.</param>
    /// <returns>The answer.</returns>
    public static ShownPlay CurrentShownPlay(DemoMode demo) => new(demo.On);
}
