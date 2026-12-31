using Cratis.Arc.Chronicle.ReadModels;
using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Workbench.Crafts.Listing;

namespace ExileAlmanac.Workbench.Crafts.Spending;

/// <summary>Records that something was used on the item, at the price it has now.</summary>
/// <param name="CraftId">The project.</param>
/// <param name="ItemId">What was used, as the price board identifies it.</param>
/// <param name="Count">How many.</param>
/// <param name="Note">What happened, if it is worth remembering.</param>
[Command]
public record SpendOnCraft(CraftId CraftId, string ItemId, int Count, string Note)
{
    [Unprotected("The price is what the player saw at that moment. A newer one does not make it wrong.")]
    public async Task<Result<CraftMaterialSpent, ValidationResult>> Handle(Craft? craft, IReadModels models, TimeProvider clock)
    {
        if (craft is not { State: CraftState.Underway })
            return ValidationResult.Error("This craft is not underway.", [nameof(CraftId)]);

        var price = (await models.GetInstances<PriceList>()).Where(list => list.League == craft.League).SelectMany(list => list.Items).FirstOrDefault(item => item.ItemId == ItemId);
        return price is null
            ? ValidationResult.Error("There is no price for this item in the craft's league.", [nameof(ItemId)])
            : new CraftMaterialSpent(ItemId, price.Name, Count, price.Divine, Note.Trim(), clock.GetUtcNow());
    }
}

public class SpendOnCraftValidator : CommandValidator<SpendOnCraft>
{
    public SpendOnCraftValidator()
    {
        RuleFor(command => command.ItemId).NotEmpty().WithMessage("Choose what you used.");
        RuleFor(command => command.Count).InclusiveBetween(1, 100_000).WithMessage("The number must be between 1 and 100,000.");
        RuleFor(command => command.Note).NotNull().MaximumLength(300).WithMessage("Use at most 300 characters.");
    }
}

[EventType("craft-material-spent")]
public record CraftMaterialSpent(string ItemId, string Name, int Count, double DivineEach, string Note, DateTimeOffset SpentAt);
