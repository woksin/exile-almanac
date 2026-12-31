using Cratis.Arc.Chronicle.ReadModels;
using ExileAlmanac.Builds.TreePlans.Listing;
using ExileAlmanac.Journal.Characters;
using ExileAlmanac.Journal.Characters.Listing;

namespace ExileAlmanac.Builds.TreePlans.Keeping;

/// <summary>Keeps a plan for the passive tree.</summary>
/// <param name="TreePlanId">The new plan.</param>
/// <param name="Character">The character it is for.</param>
/// <param name="Name">What the player calls it.</param>
/// <param name="Class">The class.</param>
/// <param name="Ascendancy">The ascendancy, or empty.</param>
/// <param name="Level">The level of the version it starts from, or 0 for an empty tree.</param>
/// <param name="Wanted">The passives the player is after.</param>
/// <param name="Planned">Every passive to take, the wanted ones included.</param>
/// <param name="Dropped">The passives to give up.</param>
/// <param name="Taken">The passives already taken where the plan starts.</param>
[Command]
public record KeepTreePlan(
    TreePlanId TreePlanId, string Character, string Name, string Class, string Ascendancy, int Level, int[] Wanted, PlannedPassive[] Planned, int[] Dropped, AllocatedPassive[] Taken)
{
    [Unprotected("Two identical plans kept in the same instant are harmless, and one of them can be put away.")]
    public async Task<Result<TreePlanKept, ValidationResult>> Handle(TreePlan? plan, IReadModels models, TimeProvider clock)
    {
        if (plan is not null)
            return ValidationResult.Error("This plan is already kept.", [nameof(TreePlanId)]);
        return (await models.GetInstances<ClaimedCharacter>()).Any(claim => !claim.Released && claim.Id.Value == Character)
            ? new TreePlanKept(Character, Name.Trim(), Class, Ascendancy, Level, Wanted, Planned, Dropped, Taken, clock.GetUtcNow())
            : ValidationResult.Error("This character is not marked as yours. Add it on the Game log page first.", [nameof(Character)]);
    }
}

public class KeepTreePlanValidator : CommandValidator<KeepTreePlan>
{
    // The whole tree has about five thousand passives, so no honest plan has more.
    const int MostPassives = 6000;

    public KeepTreePlanValidator()
    {
        RuleFor(command => command.TreePlanId).NotNull().NotEqual(TreePlanId.NotSet);
        RuleFor(command => command.Character).NotEmpty().WithMessage("Choose a character.").MaximumLength(CharacterName.MaximumLength).WithMessage("Choose a character.");
        RuleFor(command => command.Name).NotEmpty().WithMessage("Give the plan a name.").MaximumLength(80).WithMessage("Use at most 80 characters.");
        RuleFor(command => command.Class).NotEmpty().WithMessage("Choose a class.").MaximumLength(40).WithMessage("Choose a class.");
        RuleFor(command => command.Ascendancy).NotNull().MaximumLength(40);
        RuleFor(command => command.Level).InclusiveBetween(0, 100);
        RuleFor(command => command.Wanted).NotNull().Must(Fits).WithMessage("The plan has too many passives.");
        RuleFor(command => command.Planned).NotNull().Must(Fits).WithMessage("The plan has too many passives.");
        RuleFor(command => command.Dropped).NotNull().Must(Fits).WithMessage("The plan has too many passives.");
        RuleFor(command => command.Taken).NotNull().Must(Fits).WithMessage("The plan has too many passives.");
        RuleFor(command => command).Must(command => command.Planned is not { Length: 0 } || command.Dropped is not { Length: 0 })
            .WithMessage("Pick a passive to take or drop first.");
    }

    static bool Fits<T>(T[]? passives) => passives is null || passives.Length <= MostPassives;
}

[EventType("tree-plan-kept")]
public record TreePlanKept(
    string Character, string Name, string Class, string Ascendancy, int Level, int[] Wanted, PlannedPassive[] Planned, int[] Dropped, AllocatedPassive[] Taken, DateTimeOffset KeptAt);
