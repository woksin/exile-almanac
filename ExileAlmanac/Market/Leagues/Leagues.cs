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
/// <param name="League">The league, as the currency exchange names it.</param>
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
            .Must(league => board.Leagues.Count == 0 || board.Leagues.Contains(league)).WithMessage("Nothing was traded in that league in the last hour.");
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
/// <param name="Leagues">Every league with trade in the last hour, the busiest first.</param>
/// <param name="PricedUntil">The end of the last hour that was read.</param>
/// <param name="HoursLeft">How many earlier hours are still to be read.</param>
/// <param name="Reachable">Whether the last attempt reached the exchange history.</param>
[ReadModel]
public record PriceSource(string League, string[] Leagues, DateTimeOffset? PricedUntil, int HoursLeft, bool Reachable)
{
    /// <summary>The current state.</summary>
    /// <param name="board">What the collector last saw.</param>
    /// <returns>The state, again after every change.</returns>
    public static ISubject<PriceSource> CurrentPriceSource(PriceBoard board) => board.Source.AsLiveQuery();
}
