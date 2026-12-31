using System.Globalization;

namespace ExileAlmanac.Journal.Markers.Marking;

/// <summary>Marks a day as something that may explain why numbers move, such as a patch or a new controller.</summary>
/// <param name="MarkId">The mark.</param>
/// <param name="Day">The day, as yyyy-MM-dd. A day has no time zone, so it stays the day the player chose.</param>
/// <param name="What">What happened, in the player's words.</param>
[Command]
public record MarkDay(MarkId MarkId, string Day, string What)
{
    /// <summary>The most characters a mark can have.</summary>
    public const int LongestWhat = 80;

    public DayMarked Handle() => new(Day, What.Trim());
}

public class MarkDayValidator : CommandValidator<MarkDay>
{
    public MarkDayValidator()
    {
        RuleFor(command => command.MarkId).NotNull().NotEqual(MarkId.NotSet);
        RuleFor(command => command.Day).Must(day => DateOnly.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            .WithMessage("Choose a day.");
        RuleFor(command => command.What).NotEmpty().WithMessage("Say what happened.")
            .MaximumLength(MarkDay.LongestWhat).WithMessage($"Use at most {MarkDay.LongestWhat} characters.");
    }
}

[EventType("day-marked")]
public record DayMarked(string Day, string What);
