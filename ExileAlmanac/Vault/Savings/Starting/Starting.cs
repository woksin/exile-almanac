using Cratis.Arc.Chronicle.ReadModels;
using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Vault.Savings.Listing;
using ExileAlmanac.Vault.Savings.Measuring;
using ExileAlmanac.Vault.Worth.Listing;

namespace ExileAlmanac.Vault.Savings.Starting;

/// <summary>An item in the vault that counts towards a goal.</summary>
/// <param name="ItemId">The item, as the price board identifies it.</param>
/// <param name="Name">Its name.</param>
public record SavedItem(string ItemId, string Name);

/// <summary>Starts saving for a priced item, or for a sum with a name.</summary>
/// <param name="SavingId">The new goal.</param>
/// <param name="League">The league.</param>
/// <param name="ItemId">The priced item to follow, or empty for a plain sum.</param>
/// <param name="Count">How many of the item. Not used for a plain sum.</param>
/// <param name="Name">What the sum is for. A priced item brings its own name.</param>
/// <param name="Divine">The sum in Divine Orbs. Not used for a priced item.</param>
/// <param name="OnlyItemIds">The items in the vault that count, or empty when everything counted does.</param>
[Command]
public record StartSaving(SavingId SavingId, string League, string ItemId, int Count, string Name, double Divine, string[] OnlyItemIds)
{
    [Unprotected("The price and the worth are what the player saw at that moment. Newer ones do not make them wrong.")]
    public async Task<Result<SavingStarted, ValidationResult>> Handle(Saving? saving, IReadModels models, TimeProvider clock)
    {
        if (saving is not null)
            return ValidationResult.Error("This goal already exists.", [nameof(SavingId)]);

        PriceList[] lists = [.. (await models.GetInstances<PriceList>()).Where(list => list.League == League)];
        var prices = lists.SelectMany(list => list.Items).DistinctBy(item => item.ItemId).ToDictionary(item => item.ItemId);
        var wanted = prices.GetValueOrDefault(ItemId);
        if (ItemId.Length > 0 && wanted is null)
            return ValidationResult.Error("There is no price for this item in this league.", [nameof(ItemId)]);
        if (OnlyItemIds.FirstOrDefault(id => !prices.ContainsKey(id)) is { } unknown)
            return ValidationResult.Error($"There is no price for {unknown} in this league.", [nameof(OnlyItemIds)]);

        SavedItem[] only = [.. OnlyItemIds.Distinct().Select(id => new SavedItem(id, prices[id].Name))];
        var ledger = (await models.GetInstances<VaultLedger>()).FirstOrDefault(vault => vault.Id.Value == League);
        var saved = SavedWorth.Of(ledger, only, lists)?.Divine;
        return wanted is null
            ? new SavingStarted(League, string.Empty, Name.Trim(), 1, Divine, only, saved, clock.GetUtcNow())
            : new SavingStarted(League, ItemId, wanted.Name, Count, wanted.Divine, only, saved, clock.GetUtcNow());
    }
}

public class StartSavingValidator : CommandValidator<StartSaving>
{
    public StartSavingValidator()
    {
        RuleFor(command => command.SavingId).NotNull().NotEqual(SavingId.NotSet);
        RuleFor(command => command.League).NotEmpty().WithMessage("Choose a league on the Prices page first.");
        RuleFor(command => command.ItemId).NotNull();
        RuleFor(command => command.OnlyItemIds).NotNull();
        RuleFor(command => command.Count).InclusiveBetween(1, 1_000_000).WithMessage("The number must be between 1 and 1,000,000.")
            .When(command => !string.IsNullOrEmpty(command.ItemId));
        RuleFor(command => command.Name).NotEmpty().WithMessage("Say what the sum is for.").MaximumLength(100).WithMessage("Use at most 100 characters.")
            .When(command => string.IsNullOrEmpty(command.ItemId));
        RuleFor(command => command.Divine).GreaterThan(0).WithMessage("Enter a sum above zero.")
            .When(command => string.IsNullOrEmpty(command.ItemId));
    }
}

/// <summary>The player started saving for something.</summary>
/// <param name="League">The league.</param>
/// <param name="ItemId">The priced item, or empty for a plain sum.</param>
/// <param name="Name">The item's name, or what the sum is for.</param>
/// <param name="Count">How many; 1 for a plain sum.</param>
/// <param name="DivineEach">What one cost at that moment, or the sum, in Divine Orbs.</param>
/// <param name="Only">The items in the vault that count, or empty when everything counted does.</param>
/// <param name="SavedDivine">What the last count was worth at that moment, or nothing when the vault had not been counted.</param>
/// <param name="StartedAt">When.</param>
[EventType("saving-started")]
public record SavingStarted(string League, string ItemId, string Name, int Count, double DivineEach, SavedItem[] Only, double? SavedDivine, DateTimeOffset StartedAt);
