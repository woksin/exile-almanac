namespace ExileAlmanac.Demo.Showing;

/// <summary>How far the invented play has come.</summary>
public enum DemoStep
{
    /// <summary>Nothing is left to write, or the play is the player's own.</summary>
    Written = 0,

    /// <summary>The invented log is being read.</summary>
    WritingPlay = 1,

    /// <summary>The play is there; the invented trade waits for the prices.</summary>
    WaitingForPrices = 2
}

/// <summary>Holds how far the invented play has come, for as long as the almanac runs.</summary>
/// <param name="demo">The demo mode.</param>
public sealed class DemoProgress(DemoMode demo) : IDisposable
{
    readonly BehaviorSubject<DemoStep> _step = new(demo.On ? DemoStep.WritingPlay : DemoStep.Written);

    /// <summary>Gets the step, again after every change.</summary>
    public IObservable<DemoStep> Step => _step;

    /// <summary>Goes to a step.</summary>
    /// <param name="step">The step.</param>
    public void Reach(DemoStep step) => _step.OnNext(step);

    /// <inheritdoc/>
    public void Dispose() => _step.Dispose();
}

/// <summary>Whether the play on the screen is invented.</summary>
/// <param name="Invented">Whether it is.</param>
/// <param name="Step">How far it has come.</param>
[ReadModel]
public record ShownPlay(bool Invented, DemoStep Step)
{
    /// <summary>What is shown.</summary>
    /// <param name="demo">The demo mode.</param>
    /// <param name="progress">How far the invented play has come.</param>
    /// <returns>The answer, again after every step.</returns>
    public static ISubject<ShownPlay> CurrentShownPlay(DemoMode demo, DemoProgress progress) =>
        progress.Step.Select(step => new ShownPlay(demo.On, step)).AsLiveQuery();
}
