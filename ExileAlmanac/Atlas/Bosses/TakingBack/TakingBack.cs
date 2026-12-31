namespace ExileAlmanac.Atlas.Bosses.TakingBack;

/// <summary>Takes back a win that was recorded by mistake.</summary>
/// <param name="TryId">The try.</param>
[Command]
public record TakeBackBossDefeat(BossTryId TryId)
{
    public Result<BossDefeatRecordedByMistake, ValidationResult> Handle(BossWin? win, TimeProvider clock) => win?.Won == true
        ? new BossDefeatRecordedByMistake(clock.GetUtcNow())
        : ValidationResult.Error("This try is not marked as a win.", [nameof(TryId)]);
}

public class TakeBackBossDefeatValidator : CommandValidator<TakeBackBossDefeat>
{
    public TakeBackBossDefeatValidator() => RuleFor(command => command.TryId).NotNull();
}

[EventType("boss-defeat-recorded-by-mistake")]
public record BossDefeatRecordedByMistake(DateTimeOffset TakenBackAt);
