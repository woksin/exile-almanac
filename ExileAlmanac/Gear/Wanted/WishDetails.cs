using ExileAlmanac.Atlas.Waystones;
using FluentValidation;

namespace ExileAlmanac.Gear.Wanted;

/// <summary>Words from a copied line, with an optional minimum on its first number.</summary>
public record WantedModifier(string Words, double? Minimum, bool Required);

/// <summary>Which kind of weapon damage a wish asks for.</summary>
public enum DamageKind
{
    Total = 0,
    Physical = 1,
    Elemental = 2
}

/// <summary>The least damage per second the weapon must show.</summary>
public record WantedDamage(DamageKind Kind, double Minimum);

/// <summary>What the player hopes to find and what they would pay, in Divine Orbs.</summary>
public record WishDetails(string Name, string ItemClass, string Character, WantedModifier[] Modifiers, double? BudgetDivine, string Reason, WantedDamage? Damage = null, string? TradeSearch = null)
{
    internal WishDetails Clean() => this with
    {
        Name = Name.Trim(), ItemClass = ItemClass.Trim(), Character = Character.Trim(), Reason = Reason.Trim(),
        TradeSearch = string.IsNullOrWhiteSpace(TradeSearch) ? null : TradeSearch.Trim(),
        Modifiers = [.. Modifiers.Select(modifier => modifier with { Words = WaystoneLine.Read(modifier.Words).Pattern })]
    };
}

public class WishDetailsValidator : AbstractValidator<WishDetails>
{
    public WishDetailsValidator()
    {
        RuleFor(details => details.Name).NotEmpty().MaximumLength(80);
        RuleFor(details => details.ItemClass).NotEmpty().MaximumLength(80);
        RuleFor(details => details.Character).NotNull().MaximumLength(80);
        RuleFor(details => details.Reason).NotNull().MaximumLength(500);
        RuleFor(details => details.BudgetDivine).Must(WishPrice.IsOptionalPrice).WithMessage("Enter a maximum price of zero or more.");
        RuleFor(details => details.Damage!).ChildRules(damage =>
        {
            damage.RuleFor(goal => goal.Kind).IsInEnum();
            damage.RuleFor(goal => goal.Minimum).Must(value => double.IsFinite(value) && value >= 0)
                .WithMessage("Enter damage per second of zero or more.");
        });
        RuleFor(details => details.TradeSearch).MaximumLength(2000).Must(link => string.IsNullOrWhiteSpace(link) || TradeLink.IsTradeSearch(link))
            .WithMessage("Paste the address of a search on the Path of Exile 2 trade site.");
        RuleFor(details => details.Modifiers).NotNull();
        RuleForEach(details => details.Modifiers).NotNull().ChildRules(modifier =>
        {
            modifier.RuleFor(line => line.Words).NotEmpty().MaximumLength(200).Must(words => words?.Any(char.IsLetter) == true)
                .WithMessage("Write some words from the modifier, not only a number.");
            modifier.RuleFor(line => line.Minimum).Must(minimum => minimum is null || double.IsFinite(minimum.Value));
        });
    }
}

/// <summary>The almanac never calls the trade site. It only keeps an address the player made there.</summary>
internal static class TradeLink
{
    const string Site = "pathofexile.com";

    internal static bool IsTradeSearch(string link) =>
        Uri.TryCreate(link.Trim(), UriKind.Absolute, out var address) && address.Scheme == Uri.UriSchemeHttps && address.UserInfo.Length == 0 &&
        (address.Host == Site || address.Host.EndsWith("." + Site, StringComparison.Ordinal)) &&
        address.AbsolutePath.StartsWith("/trade2/", StringComparison.Ordinal);
}

internal static class WishPrice
{
    internal static bool IsOptionalPrice(double? price) => price is null || double.IsFinite(price.Value) && price.Value >= 0;
}
