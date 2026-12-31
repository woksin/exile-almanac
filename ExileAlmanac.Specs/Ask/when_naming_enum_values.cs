using ExileAlmanac.Mcp;

namespace ExileAlmanac.Specs.Ask;

public class when_naming_enum_values
{
    public static TheoryData<Type, string[]> Named => new()
    {
        { typeof(global::ExileAlmanac.Journal.Areas.AreaKind), Words.AreaKind },
        { typeof(global::ExileAlmanac.Today.SinceLastHere.BriefingKind), Words.BriefingKind },
        { typeof(global::ExileAlmanac.Builds.Comparing.ChangeKind), Words.ChangeKind },
        { typeof(global::ExileAlmanac.Journal.Sessions.Debrief.ComparedMeasure), Words.ComparedMeasure },
        { typeof(global::ExileAlmanac.Workbench.Crafts.Listing.CraftState), Words.CraftState },
        { typeof(global::ExileAlmanac.Atlas.Drops.Rates.DropScope), Words.DropScope },
        { typeof(global::ExileAlmanac.Journal.Plans.Foreseeing.EstimateBasis), Words.EstimateBasis },
        { typeof(global::ExileAlmanac.Gear.GearSlot), Words.GearSlot },
        { typeof(global::ExileAlmanac.Gear.Reading.GearStat), Words.GearStat },
        { typeof(global::ExileAlmanac.Journal.Plans.Foreseeing.PlanFit), Words.PlanFit },
        { typeof(global::ExileAlmanac.Journal.Plans.Planning.PlanStepKind), Words.PlanStepKind },
        { typeof(global::ExileAlmanac.Vault.Sales.Listing.SaleState), Words.SaleState },
        { typeof(global::ExileAlmanac.Vault.Savings.Listing.SavingState), Words.SavingState },
        { typeof(global::ExileAlmanac.Recap.ThenAndNow.StartKind), Words.StartKind },
        { typeof(global::ExileAlmanac.Recap.ThenAndNow.StartMeasure), Words.StartMeasure }
    };

    // The names are matched to the values by position, so a new or reordered value must be noticed.
    [Theory]
    [MemberData(nameof(Named))]
    public void should_have_a_name_for_every_value(Type values, string[] names) =>
        Enum.GetValues(values).Cast<object>().Select(Convert.ToInt32).ShouldEqual(Enumerable.Range(0, names.Length));
}
