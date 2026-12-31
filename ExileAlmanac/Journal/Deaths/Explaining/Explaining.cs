namespace ExileAlmanac.Journal.Deaths.Explaining;

/// <summary>Writes down what killed the player, which the log never says. Explaining again replaces the earlier explanation.</summary>
/// <param name="DeathId">The death.</param>
/// <param name="Cause">What killed the player, in their own words.</param>
/// <param name="Lesson">What to do differently, or empty.</param>
[Command]
public record ExplainDeath(DeathId DeathId, string Cause, string Lesson)
{
    public DeathExplained Handle(TimeProvider clock) => new(Cause.Trim(), Lesson.Trim(), clock.GetUtcNow());
}

public class ExplainDeathValidator : CommandValidator<ExplainDeath>
{
    public ExplainDeathValidator()
    {
        RuleFor(command => command.DeathId).NotNull();
        RuleFor(command => command.Cause).NotEmpty().WithMessage("Write what killed you.").MaximumLength(80).WithMessage("Use at most 80 characters for the cause.");
        RuleFor(command => command.Lesson).NotNull().MaximumLength(500).WithMessage("Use at most 500 characters for the lesson.");
    }
}

[EventType("death-explained")]
public record DeathExplained(string Cause, string Lesson, DateTimeOffset ExplainedAt);
