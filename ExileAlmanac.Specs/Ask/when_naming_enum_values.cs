using ExileAlmanac.Mcp;

namespace ExileAlmanac.Specs.Ask;

public class when_naming_enum_values
{
    public static TheoryData<Type, string[]> Named => new()
    {
        { typeof(Journal.Areas.AreaKind), Words.AreaKind },
        { typeof(Today.SinceLastHere.BriefingKind), Words.BriefingKind },
        { typeof(Builds.Comparing.ChangeKind), Words.ChangeKind },
        { typeof(Journal.Sessions.Debrief.ComparedMeasure), Words.ComparedMeasure },
        { typeof(Workbench.Crafts.Listing.CraftState), Words.CraftState },
        { typeof(Atlas.Drops.Rates.DropScope), Words.DropScope },
        { typeof(Journal.Plans.Foreseeing.EstimateBasis), Words.EstimateBasis },
        { typeof(Gear.GearSlot), Words.GearSlot },
        { typeof(Gear.Reading.GearStat), Words.GearStat },
        { typeof(Journal.Plans.Foreseeing.PlanFit), Words.PlanFit },
        { typeof(Journal.Plans.Planning.PlanStepKind), Words.PlanStepKind },
        { typeof(Vault.Sales.Listing.SaleState), Words.SaleState }
    };

    // The names are matched to the values by position, so a new or reordered value must be noticed.
    [Theory]
    [MemberData(nameof(Named))]
    public void should_have_a_name_for_every_value(Type values, string[] names) =>
        Enum.GetValues(values).Cast<object>().Select(Convert.ToInt32).ShouldEqual(Enumerable.Range(0, names.Length));
}
