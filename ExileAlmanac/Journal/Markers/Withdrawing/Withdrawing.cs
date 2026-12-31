using ExileAlmanac.Journal.Markers.Listing;

namespace ExileAlmanac.Journal.Markers.Withdrawing;

/// <summary>Takes back a mark on a day.</summary>
/// <param name="MarkId">The mark.</param>
[Command]
public record WithdrawDayMark(MarkId MarkId)
{
    public Result<DayMarkWithdrawn, ValidationResult> Handle(DayMark? mark) => mark is not null
        ? new DayMarkWithdrawn()
        : ValidationResult.Error("This mark was already withdrawn.", [nameof(MarkId)]);
}

[EventType("day-mark-withdrawn")]
public record DayMarkWithdrawn;
