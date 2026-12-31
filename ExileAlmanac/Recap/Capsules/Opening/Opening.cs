using Cratis.Arc.Chronicle.ReadModels;
using ExileAlmanac.Journal.Characters.Listing;
using ExileAlmanac.Journal.Sessions;
using ExileAlmanac.Journal.Sessions.Listing;
using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Recap.Capsules.Listing;

namespace ExileAlmanac.Recap.Capsules.Opening;

/// <summary>Opens a capsule whose time has come.</summary>
/// <param name="CapsuleId">The capsule.</param>
[Command]
public record OpenCapsule(CapsuleId CapsuleId)
{
    [Unprotected("What the capsule waited for has happened and stays so, whatever is recorded meanwhile.")]
    public async Task<Result<CapsuleOpened, ValidationResult>> Handle(SealedCapsule? capsule, IReadModels models, TimeProvider clock)
    {
        if (capsule is null or { OpenedAt: not null })
            return ValidationResult.Error("This capsule is already open.", [nameof(CapsuleId)]);

        var now = clock.GetUtcNow();
        var visits = Timeline.Build(await models.GetInstances<PlaySession>(), await models.GetInstances<ClaimedCharacter>());
        return capsule.ReadyAt(visits, await models.GetInstances<PriceList>(), now) is null
            ? ValidationResult.Error("This capsule is still sealed.", [nameof(CapsuleId)])
            : new CapsuleOpened(now);
    }
}

[EventType("capsule-opened")]
public record CapsuleOpened(DateTimeOffset OpenedAt);
