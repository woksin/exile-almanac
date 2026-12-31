using ExileAlmanac.Atlas.Waystones.Opened;

namespace ExileAlmanac.Atlas.Waystones.Opening;

/// <summary>Writes down that the player is opening a waystone. Which map it became is worked out from the game log.</summary>
/// <param name="WaystoneId">The waystone.</param>
/// <param name="Name">Its name.</param>
/// <param name="Rarity">Its rarity.</param>
/// <param name="Tier">Its tier, or 0 when the text did not say.</param>
/// <param name="Corrupted">Whether it was corrupted.</param>
/// <param name="Unidentified">Whether its modifiers were hidden.</param>
/// <param name="Properties">The lines with a label, as copied.</param>
/// <param name="Modifiers">The modifiers with their numbers, as copied.</param>
/// <param name="OpenedAt">When it was opened, or nothing for now.</param>
[Command]
public record OpenWaystone(
    OpenedWaystoneId WaystoneId, string Name, string Rarity, int Tier, bool Corrupted, bool Unidentified, string[] Properties, string[] Modifiers, DateTimeOffset? OpenedAt)
{
    /// <summary>More lines than any waystone has, to refuse other text.</summary>
    internal const int MostLines = 60;

    public Result<WaystoneOpened, ValidationResult> Handle(OpenedWaystone? waystone, TimeProvider clock) => waystone is null
        ? new WaystoneOpened(Name, Rarity, Tier, Corrupted, Unidentified, Properties, Modifiers, OpenedAt ?? clock.GetUtcNow())
        : ValidationResult.Error("This waystone is already written down.", [nameof(WaystoneId)]);
}

public class OpenWaystoneValidator : CommandValidator<OpenWaystone>
{
    public OpenWaystoneValidator(TimeProvider clock)
    {
        RuleFor(command => command.WaystoneId).NotNull().NotEqual(OpenedWaystoneId.NotSet);
        RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
        RuleFor(command => command.Rarity).NotNull().MaximumLength(50);
        RuleFor(command => command.Tier).InclusiveBetween(0, 999);
        RuleFor(command => command.Properties).Must(AreLines).WithMessage("These are not the lines of one waystone.");
        RuleFor(command => command.Modifiers).Must(AreLines).WithMessage("These are not the lines of one waystone.");
        RuleFor(command => command.OpenedAt).Must(at => at is null || at <= clock.GetUtcNow()).WithMessage("A waystone cannot be opened later than now.");
    }

    static bool AreLines(string[] lines) => lines is { Length: <= OpenWaystone.MostLines } && lines.All(line => line is { Length: > 0 and <= 500 });
}

[EventType("waystone-opened")]
public record WaystoneOpened(
    string Name, string Rarity, int Tier, bool Corrupted, bool Unidentified, string[] Properties, string[] Modifiers, DateTimeOffset OpenedAt);
