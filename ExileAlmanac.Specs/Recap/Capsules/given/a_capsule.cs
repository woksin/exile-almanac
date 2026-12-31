using Cratis.Chronicle.Testing.EventSequences;
using ExileAlmanac.Market.Watches;
using ExileAlmanac.Recap.Capsules;
using ExileAlmanac.Recap.Capsules.Listing;

namespace ExileAlmanac.Specs.Recap.Capsules.given;

public class a_capsule : Specification
{
    protected static readonly DateTimeOffset _sealedAt = Play.Noon(1);
    protected readonly CapsuleId _id = Guid.NewGuid();
    protected readonly EventScenario _events = new();

    void Destroy() => _events.Dispose();

    protected static CapsuleLock Until(DateTimeOffset opensAt) => new(CapsuleKey.Date, opensAt, string.Empty, 0, "League", string.Empty, string.Empty, PriceDirection.Unknown, 0);

    protected static CapsuleLock UntilLevel(int level) => new(CapsuleKey.Level, null, "Wayfarer", level, "League", string.Empty, string.Empty, PriceDirection.Unknown, 0);

    protected static CapsuleLock UntilOrbCosts(double price) => new(CapsuleKey.Price, null, string.Empty, 0, "League", "orb", "Orb", PriceDirection.AtLeast, price);

    protected SealedCapsule Capsule(CapsuleLock seal, DateTimeOffset? openedAt = null) => new(_id, "I will do it", seal, _sealedAt, openedAt);
}
