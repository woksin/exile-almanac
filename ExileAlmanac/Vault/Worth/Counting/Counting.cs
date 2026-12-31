using Cratis.Arc.Chronicle.ReadModels;
using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Vault.Worth.Listing;

namespace ExileAlmanac.Vault.Worth.Counting;

/// <summary>Identifies what the player owns in one league.</summary>
/// <param name="Value">The league.</param>
public record VaultId(string Value) : EventSourceId<string>(Value)
{
    /// <summary>Converts a league to the identity of its vault.</summary>
    /// <param name="league">The league.</param>
    public static implicit operator VaultId(string league) => new(league);
}

/// <summary>How many of an item the player has.</summary>
/// <param name="ItemId">The item, as the price board identifies it.</param>
/// <param name="Count">How many.</param>
public record ItemCount(string ItemId, int Count);

/// <summary>An item that was counted, with what one was worth at that moment.</summary>
/// <param name="ItemId">The item.</param>
/// <param name="Name">Its name.</param>
/// <param name="Count">How many; 0 for one that was there at the previous count and is gone.</param>
/// <param name="DivineEach">What one was worth, in Divine Orbs.</param>
public record CountedItem(string ItemId, string Name, int Count, double DivineEach);

/// <summary>Records what the player has at one moment, at that moment's prices.</summary>
/// <param name="League">The league.</param>
/// <param name="Items">Everything counted.</param>
[Command]
public record CountVault(VaultId League, ItemCount[] Items)
{
    [Unprotected("The price is what the player saw at that moment. A newer one does not make it wrong.")]
    public async Task<Result<VaultCounted, ValidationResult>> Handle(VaultLedger? ledger, IReadModels models, TimeProvider clock)
    {
        var prices = (await models.GetInstances<PriceList>()).Where(list => list.League == League.Value)
            .SelectMany(list => list.Items).DistinctBy(item => item.ItemId).ToDictionary(item => item.ItemId);
        if (Items.FirstOrDefault(item => !prices.ContainsKey(item.ItemId)) is { } unknown)
            return ValidationResult.Error($"There is no price for {unknown.ItemId} in this league.", [nameof(Items)]);

        // Something that is gone is counted as zero, so its last price still explains the change in worth.
        var gone = (ledger?.Counts.LastOrDefault()?.Items ?? []).Where(before => before.Count > 0 && Items.All(item => item.ItemId != before.ItemId))
            .Select(before => new CountedItem(before.ItemId, before.Name, 0, prices.GetValueOrDefault(before.ItemId)?.Divine ?? before.DivineEach));
        return new VaultCounted(
            [.. Items.Select(item => new CountedItem(item.ItemId, prices[item.ItemId].Name, item.Count, prices[item.ItemId].Divine)), .. gone], clock.GetUtcNow());
    }
}

public class CountVaultValidator : CommandValidator<CountVault>
{
    public CountVaultValidator()
    {
        RuleFor(command => command.League).NotNull();
        RuleFor(command => command.Items).NotEmpty().WithMessage("Add at least one item.")
            .Must(items => items == null || items.DistinctBy(item => item.ItemId).Count() == items.Length).WithMessage("Each item can only be counted once.");
        RuleForEach(command => command.Items).ChildRules(item =>
        {
            item.RuleFor(value => value.ItemId).NotEmpty();
            item.RuleFor(value => value.Count).InclusiveBetween(1, 1_000_000).WithMessage("A count must be between 1 and 1,000,000.");
        });
    }
}

[EventType("vault-counted")]
public record VaultCounted(CountedItem[] Items, DateTimeOffset CountedAt);
