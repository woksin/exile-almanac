using ExileAlmanac.Gear.Reading;

namespace ExileAlmanac.Gear.Resistances;

/// <summary>One resistance added up.</summary>
/// <param name="Element">Which resistance.</param>
/// <param name="FromGear">What the worn items give.</param>
/// <param name="FromElsewhere">What everything else gives, with the penalty taken off; null until the player has typed it.</param>
/// <param name="Total">The sum, which can be above the maximum.</param>
/// <param name="Maximum">The most that counts.</param>
/// <param name="Missing">How far the total is below the maximum, negative when there is some to spare; null until the rest is known.</param>
public record ResistanceTotal(GearStat Element, double FromGear, double? FromElsewhere, double Total, double Maximum, double? Missing);

/// <summary>Adds up resistances against their maximum.</summary>
public static class ResistanceTotals
{
    // A maximum is 75% by default and can never be above 90%: https://www.poe2wiki.net/wiki/Resistance
    const double DefaultMaximum = 75;
    const double HighestMaximum = 90;

    /// <summary>Adds up the four resistances.</summary>
    /// <param name="gear">What the worn items give.</param>
    /// <param name="note">What the player last typed, or null.</param>
    /// <param name="gearThen">What the items worn at the time of the note gave.</param>
    /// <returns>Fire, cold, lightning and chaos.</returns>
    public static ResistanceTotal[] Build(StatTotal[] gear, ResistanceNote? note, StatTotal[] gearThen) =>
    [
        One(gear, note, gearThen, GearStat.FireResistance, note?.Fire),
        One(gear, note, gearThen, GearStat.ColdResistance, note?.Cold),
        One(gear, note, gearThen, GearStat.LightningResistance, note?.Lightning),
        One(gear, note, gearThen, GearStat.ChaosResistance, note?.Chaos)
    ];

    internal static ResistanceTotal WithGear(ResistanceTotal before, double fromGear, double maximumFromGear) =>
        Total(before.Element, before.FromElsewhere, fromGear, maximumFromGear);

    internal static double Effective(double total, double maximumFromGear) => Math.Min(total, Maximum(maximumFromGear));

    internal static GearStat MaximumStat(GearStat element) => element switch
    {
        GearStat.FireResistance => GearStat.MaximumFireResistance,
        GearStat.ColdResistance => GearStat.MaximumColdResistance,
        GearStat.LightningResistance => GearStat.MaximumLightningResistance,
        GearStat.ChaosResistance => GearStat.MaximumChaosResistance,
        _ => GearStat.Unknown
    };

    static double Maximum(double fromGear) => Math.Min(HighestMaximum, DefaultMaximum + fromGear);

    static ResistanceTotal Total(GearStat element, double? elsewhere, double fromGear, double maximumFromGear)
    {
        var total = fromGear + (elsewhere ?? 0);
        var most = Maximum(maximumFromGear);
        return new(element, fromGear, elsewhere, total, most, elsewhere is null ? null : most - total);
    }

    static ResistanceTotal One(StatTotal[] gear, ResistanceNote? note, StatTotal[] gearThen, GearStat element, double? typed)
    {
        // The campaign penalty lowers the elemental resistances only, according to the same page.
        var elsewhere = note is null ? null :
            note.FromPanel ? typed - gearThen.Get(element) :
            element == GearStat.ChaosResistance ? typed : typed - note.Penalty;
        return Total(element, elsewhere, gear.Get(element), gear.Get(MaximumStat(element)));
    }
}
