using ExileAlmanac.Atlas.Waystones;
using FluentValidation;

namespace ExileAlmanac.Gear.Wanted;

/// <summary>Words from a copied line, with an optional minimum on its first number.</summary>
public record WantedModifier(string Words, double? Minimum, bool Required);

/// <summary>What the player hopes to find and what they would pay, in Divine Orbs.</summary>
public record WishDetails(string Name, string ItemClass, string Character, WantedModifier[] Modifiers, double? BudgetDivine, string Reason)
{
    internal WishDetails Clean() => new(Name.Trim(), ItemClass.Trim(), Character.Trim(),
        [.. Modifiers.Select(modifier => modifier with { Words = WaystoneLine.Read(modifier.Words).Pattern })], BudgetDivine, Reason.Trim());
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
        RuleFor(details => details.Modifiers).NotNull();
        RuleForEach(details => details.Modifiers).NotNull().ChildRules(modifier =>
        {
            modifier.RuleFor(line => line.Words).NotEmpty().MaximumLength(200).Must(words => words?.Any(char.IsLetter) == true)
                .WithMessage("Write some words from the modifier, not only a number.");
            modifier.RuleFor(line => line.Minimum).Must(minimum => minimum is null || double.IsFinite(minimum.Value));
        });
    }
}

internal static class WishPrice
{
    internal static bool IsOptionalPrice(double? price) => price is null || double.IsFinite(price.Value) && price.Value >= 0;
}
