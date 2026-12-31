using ExileAlmanac.Market.Prices.Collecting;

namespace ExileAlmanac.Market.Leagues;

/// <summary>Identifies the one league choice on this machine.</summary>
/// <param name="Value">The underlying identifier.</param>
public record LeagueChoiceId(string Value) : EventSourceId<string>(Value)
{
    /// <summary>The choice on this machine.</summary>
    public static readonly LeagueChoiceId ThisMachine = new("this-machine");
}

/// <summary>Chooses the league whose prices the almanac follows.</summary>
/// <param name="League">The league, as poe.ninja names it.</param>
[Command]
public record ChooseLeague(string League) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => LeagueChoiceId.ThisMachine;

    public IEnumerable<object> Handle(ChosenLeague? chosen) => chosen?.Name == League ? [] : [new LeagueChosen(League)];
}

public class ChooseLeagueValidator : CommandValidator<ChooseLeague>
{
    public ChooseLeagueValidator(PriceBoard board) =>
        RuleFor(command => command.League)
            .NotEmpty().WithMessage("Choose a league.")
            .Must(league => board.Leagues.Count == 0 || board.Leagues.Contains(league)).WithMessage("poe.ninja has no prices for that league.");
}

[EventType("league-chosen")]
public record LeagueChosen(string League);

/// <summary>The league whose prices are followed.</summary>
/// <param name="Id">Always this machine.</param>
/// <param name="Name">The league.</param>
[ReadModel]
public record ChosenLeague(string Id, string Name)
{
    public static ChosenLeague Reduce(LeagueChosen chosen, ChosenLeague? current, EventContext context) => new(context.EventSourceId.Value, chosen.League);
}

/// <summary>What collecting prices looks like right now.</summary>
/// <param name="League">The followed league, or empty until one is known.</param>
/// <param name="Leagues">Every league with prices.</param>
/// <param name="CheckedAt">When prices were last fetched.</param>
/// <param name="Reachable">Whether the last attempt reached poe.ninja.</param>
[ReadModel]
public record PriceSource(string League, string[] Leagues, DateTimeOffset? CheckedAt, bool Reachable)
{
    /// <summary>The current state.</summary>
    /// <param name="board">What the collector last saw.</param>
    /// <returns>The state, again after every change.</returns>
    public static ISubject<PriceSource> CurrentPriceSource(PriceBoard board) => board.Source.AsLiveQuery();
}
