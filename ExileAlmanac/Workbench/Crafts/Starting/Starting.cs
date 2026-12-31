using ExileAlmanac.Vault.Items;
using ExileAlmanac.Workbench.Crafts.Listing;

namespace ExileAlmanac.Workbench.Crafts.Starting;

/// <summary>Starts a crafting project.</summary>
/// <param name="CraftId">The new project.</param>
/// <param name="League">The league.</param>
/// <param name="Goal">What the player is trying to make.</param>
/// <param name="ItemText">The base item copied from the game, or empty.</param>
/// <param name="BaseDivine">What the base item cost, in Divine Orbs.</param>
[Command]
public record StartCraft(CraftId CraftId, string League, string Goal, string ItemText, double BaseDivine)
{
    public IEnumerable<object> Handle(Craft? craft, TimeProvider clock)
    {
        if (craft is not null)
            yield break;

        yield return new CraftStarted(League, Goal.Trim(), BaseDivine, clock.GetUtcNow());
        if (Vault.Items.ItemText.Parse(ItemText) is { } item)
            yield return new CraftBaseChosen(item);
    }
}

public class StartCraftValidator : CommandValidator<StartCraft>
{
    public StartCraftValidator()
    {
        RuleFor(command => command.CraftId).NotNull().NotEqual(CraftId.NotSet);
        RuleFor(command => command.League).NotEmpty().WithMessage("Choose a league on the Prices page first.");
        RuleFor(command => command.Goal).NotEmpty().WithMessage("Say what you want to make.").MaximumLength(120).WithMessage("Use at most 120 characters.");
        RuleFor(command => command.ItemText).Must(text => string.IsNullOrWhiteSpace(text) || Vault.Items.ItemText.Parse(text) is not null)
            .WithMessage("This is not a copied item. In the game, point at the item, press Ctrl+C, and paste it here.");
        RuleFor(command => command.BaseDivine).GreaterThanOrEqualTo(0).WithMessage("A cost cannot be below zero.");
    }
}

[EventType("craft-started")]
public record CraftStarted(string League, string Goal, double BaseDivine, DateTimeOffset StartedAt);

[EventType("craft-base-chosen")]
public record CraftBaseChosen(ItemText Item);
