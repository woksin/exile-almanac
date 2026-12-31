using Cratis.Arc.Chronicle.ReadModels;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Listing;
using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Market.Watches;
using ExileAlmanac.Recap.Capsules.Listing;

namespace ExileAlmanac.Recap.Capsules.Sealing;

/// <summary>Seals a note until a date, a level or a price.</summary>
/// <param name="CapsuleId">The new capsule.</param>
/// <param name="Note">What the player wrote.</param>
/// <param name="Key">What opens it.</param>
/// <param name="OpensAt">The date, for a date.</param>
/// <param name="Character">The character, for a level.</param>
/// <param name="Level">The level, for a level.</param>
/// <param name="League">The followed league, or empty.</param>
/// <param name="ItemId">The item, for a price.</param>
/// <param name="Direction">Which way the price has to go, for a price.</param>
/// <param name="Price">The price in Divine Orbs, or in Exalted Orbs for the Divine Orb itself.</param>
[Command]
public record SealCapsule(
    CapsuleId CapsuleId, string Note, CapsuleKey Key, DateTimeOffset? OpensAt, string Character, int Level, string League, string ItemId, PriceDirection Direction, double Price)
{
    [Unprotected("Levels and prices only move on. A newer one does not make a sealed note wrong; the capsule is then ready at once.")]
    public async Task<Result<CapsuleSealed, ValidationResult>> Handle(SealedCapsule? capsule, IReadModels models, TimeProvider clock)
    {
        if (capsule is not null)
            return ValidationResult.Error("This capsule is already sealed.", [nameof(CapsuleId)]);

        var now = clock.GetUtcNow();
        var seal = new CapsuleLock(Key, null, string.Empty, 0, League ?? string.Empty, string.Empty, string.Empty, PriceDirection.Unknown, 0);
        switch (Key)
        {
            case CapsuleKey.Level:
                var visits = Timeline.Build(await models.GetInstances<PlaySession>(), await models.GetInstances<ClaimedCharacter>());
                if (visits.All(visit => visit.Character != Character))
                    return ValidationResult.Error("Choose one of your characters.", [nameof(Character)]);
                if (Moment.LevelOf(visits, Character, now) is var reached && reached >= Level)
                    return ValidationResult.Error($"{Character} is already level {reached}.", [nameof(Level)]);
                seal = seal with { Character = Character, Level = Level };
                break;
            case CapsuleKey.Price:
                PriceList[] lists = [.. await models.GetInstances<PriceList>()];
                var item = lists.Where(list => list.League == seal.League).SelectMany(list => list.Items).FirstOrDefault(priced => priced.ItemId == ItemId);
                var history = Quotes.History(lists, seal.League, ItemId);
                if (item is null || history.Length == 0)
                    return ValidationResult.Error("There is no price for this item in this league.", [nameof(ItemId)]);
                seal = seal with { ItemId = ItemId, ItemName = item.Name, Direction = Direction, Price = Price };
                if (seal.IsReachedBy(history[^1].Divine))
                    return ValidationResult.Error("The price is already there. Choose one it has yet to reach.", [nameof(Price)]);
                break;
            default:
                seal = seal with { OpensAt = OpensAt };
                break;
        }
        return new CapsuleSealed(Note.Trim(), seal, now);
    }
}

public class SealCapsuleValidator : CommandValidator<SealCapsule>
{
    public SealCapsuleValidator(TimeProvider clock)
    {
        RuleFor(command => command.CapsuleId).NotNull().NotEqual(CapsuleId.NotSet);
        RuleFor(command => command.Note).NotEmpty().WithMessage("Write something to your later self.").MaximumLength(1000).WithMessage("Use at most 1,000 characters.");
        RuleFor(command => command.Key).IsInEnum().NotEqual(CapsuleKey.Unknown).WithMessage("Choose what opens it.");
        When(command => command.Key == CapsuleKey.Date, () =>
            RuleFor(command => command.OpensAt).NotNull().WithMessage("Choose a date.").Must(at => at is null || at > clock.GetUtcNow()).WithMessage("Choose a date that has yet to come."));
        When(command => command.Key == CapsuleKey.Level, () =>
        {
            RuleFor(command => command.Character).NotEmpty().WithMessage("Choose one of your characters.");
            RuleFor(command => command.Level).InclusiveBetween(2, 100).WithMessage("A level must be between 2 and 100.");
        });
        When(command => command.Key == CapsuleKey.Price, () =>
        {
            RuleFor(command => command.ItemId).NotEmpty().WithMessage("Choose an item from the list.");
            RuleFor(command => command.Direction).IsInEnum().NotEqual(PriceDirection.Unknown).WithMessage("Choose whether the price rises or falls.");
            RuleFor(command => command.Price).GreaterThan(0).WithMessage("Enter a price above zero.");
        });
    }
}

[EventType("capsule-sealed")]
public record CapsuleSealed(string Note, CapsuleLock Lock, DateTimeOffset SealedAt);
