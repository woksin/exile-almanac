namespace ExileAlmanac.Atlas.Bosses.Winning;

/// <summary>Records that the player beat the boss in a try.</summary>
/// <param name="TryId">The try.</param>
/// <param name="Note">What worked, or empty.</param>
[Command]
public record RecordBossDefeat(BossTryId TryId, string Note)
{
    public Result<BossDefeated, ValidationResult> Handle(BossWin? win, TimeProvider clock) => win?.Won == true
        ? ValidationResult.Error("This try is already marked as a win.", [nameof(TryId)])
        : new BossDefeated(Note.Trim(), clock.GetUtcNow());
}

public class RecordBossDefeatValidator : CommandValidator<RecordBossDefeat>
{
    public RecordBossDefeatValidator()
    {
        RuleFor(command => command.TryId).NotNull();
        RuleFor(command => command.TryId).Must(BossArenas.Holds).When(command => command.TryId is not null).WithMessage("The almanac does not know this area as a boss arena.");
        RuleFor(command => command.Note).NotNull().MaximumLength(500).WithMessage("Use at most 500 characters.");
    }
}

[EventType("boss-defeated")]
public record BossDefeated(string Note, DateTimeOffset RecordedAt);
