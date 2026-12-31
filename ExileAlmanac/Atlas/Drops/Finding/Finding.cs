using Cratis.Arc.Chronicle.ReadModels;
using ExileAlmanac.Atlas.Drops.Listing;
using ExileAlmanac.Vault.Items;

namespace ExileAlmanac.Atlas.Drops.Finding;

/// <summary>Logs something that dropped.</summary>
/// <param name="DropId">The new drop.</param>
/// <param name="League">The league.</param>
/// <param name="Text">The item copied from the game, or its name with an optional number.</param>
/// <param name="RunId">The map it dropped in, or empty for the map the player is in or was in last.</param>
[Command]
public record LogDrop(DropId DropId, string League, string Text, string RunId)
{
    [Unprotected("The map is the one the player saw. A newer one does not make it wrong, and the drop can be moved.")]
    public async Task<Result<DropFound, ValidationResult>> Handle(Drop? drop, IReadModels models, TimeProvider clock)
    {
        if (drop is not null)
            return ValidationResult.Error("This drop is already logged.", [nameof(DropId)]);

        var maps = await DropBook.Maps(models);
        if (maps.Length == 0)
            return ValidationResult.Error("The almanac has not seen you in a map yet. Read your game log first.", [nameof(RunId)]);

        var run = string.IsNullOrEmpty(RunId) ? DropBook.Latest(maps) : maps.FirstOrDefault(run => run.Id == RunId);
        return run is null
            ? ValidationResult.Error("That map is not in your log.", [nameof(RunId)])
            : new DropFound(League, FoundItem.Read(Text)!, run.Id, clock.GetUtcNow());
    }
}

public class LogDropValidator : CommandValidator<LogDrop>
{
    public LogDropValidator()
    {
        RuleFor(command => command.DropId).NotNull().NotEqual(DropId.NotSet);
        RuleFor(command => command.League).NotEmpty().WithMessage("Choose a league on the Prices page first.");
        RuleFor(command => command.Text).Must(text => FoundItem.Read(text) is not null)
            .WithMessage("Type the name of what dropped, with a number in front if there were more, or paste a copied item.");
    }
}

[EventType("drop-found")]
public record DropFound(string League, ItemText Item, string RunId, DateTimeOffset FoundAt);
