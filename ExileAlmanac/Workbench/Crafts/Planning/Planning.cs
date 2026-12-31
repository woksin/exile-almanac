using Cratis.Arc.Chronicle.ReadModels;
using ExileAlmanac.Market.Prices.Listing;
using ExileAlmanac.Workbench.Crafts.Listing;
using ExileAlmanac.Workbench.Crafts.Plans;

namespace ExileAlmanac.Workbench.Crafts.Planning;

/// <summary>One step as the player writes it: either a chance and then as many tries as it takes, or a fixed number of tries.</summary>
/// <param name="ItemId">What each try uses, as the price board identifies it.</param>
/// <param name="PerTry">How many each try uses.</param>
/// <param name="Percent">The chance the player gives each try, in percent; 0 when the number of tries is fixed.</param>
/// <param name="Tries">The fixed number of tries; 0 when it follows from the chance.</param>
public record StepIdea(string ItemId, int PerTry, double Percent, int Tries);

/// <summary>Plans a craft, before or just after it starts. Planning again replaces the earlier plan.</summary>
/// <param name="CraftId">The project.</param>
/// <param name="League">The league.</param>
/// <param name="Goal">What the player wants to make.</param>
/// <param name="BaseDivine">What the base item costs, in Divine Orbs.</param>
/// <param name="StopDivine">Where the player means to stop, base included, in Divine Orbs; 0 for no limit.</param>
/// <param name="Steps">The steps, in order.</param>
/// <param name="BuyDivine">What the finished item costs to buy, in Divine Orbs, if the player said.</param>
[Command]
public record PlanCraft(CraftId CraftId, string League, string Goal, double BaseDivine, double StopDivine, StepIdea[] Steps, double? BuyDivine = null)
{
    /// <summary>The most steps a plan can have.</summary>
    public const int MostSteps = 12;

    [Unprotected("The prices are what the player saw while planning. Newer ones do not make them wrong.")]
    public async Task<Result<CraftPlanned, ValidationResult>> Handle(Craft? craft, IReadModels models, TimeProvider clock)
    {
        // A plan changed halfway would only be compared with itself.
        if (craft is { Steps.Length: > 0 } or { State: CraftState.Finished })
            return ValidationResult.Error("Something was already used on this craft, so its plan stays as it was.", [nameof(CraftId)]);

        var league = craft?.League ?? League;
        var prices = (await models.GetInstances<PriceList>()).Where(list => list.League == league).SelectMany(list => list.Items)
            .DistinctBy(item => item.ItemId).ToDictionary(item => item.ItemId);
        return Steps.Any(step => !prices.ContainsKey(step.ItemId))
            ? ValidationResult.Error("There is no price for one of these items in this league.", [nameof(Steps)])
            : new CraftPlanned(
                league, craft?.Goal ?? Goal.Trim(), craft?.BaseDivine ?? BaseDivine, StopDivine,
                [.. Steps.Select(step => new PlannedStep(step.ItemId, prices[step.ItemId].Name, step.PerTry, step.Percent, step.Tries, prices[step.ItemId].Divine))], clock.GetUtcNow(), BuyDivine > 0 ? BuyDivine : null);
    }
}

public class PlanCraftValidator : CommandValidator<PlanCraft>
{
    public PlanCraftValidator()
    {
        RuleFor(command => command.CraftId).NotNull().NotEqual(CraftId.NotSet);
        RuleFor(command => command.League).NotEmpty().WithMessage("Choose a league on the Prices page first.");
        RuleFor(command => command.Goal).NotEmpty().WithMessage("Say what you want to make.").MaximumLength(120).WithMessage("Use at most 120 characters.");
        RuleFor(command => command.BaseDivine).GreaterThanOrEqualTo(0).WithMessage("A cost cannot be below zero.");
        RuleFor(command => command.StopDivine).GreaterThanOrEqualTo(0).WithMessage("A limit cannot be below zero.");
        RuleFor(command => command.BuyDivine).GreaterThanOrEqualTo(0).WithMessage("A cost cannot be below zero.");
        RuleFor(command => command.Steps).NotEmpty().WithMessage("Add at least one step.")
            .Must(steps => steps is null || steps.Length <= PlanCraft.MostSteps).WithMessage($"Use at most {PlanCraft.MostSteps} steps.");
        RuleForEach(command => command.Steps).ChildRules(step =>
        {
            step.RuleFor(one => one.ItemId).NotEmpty().WithMessage("Choose what the step uses.");
            step.RuleFor(one => one.PerTry).InclusiveBetween(1, 1000).WithMessage("A try can use between 1 and 1,000.");
            step.RuleFor(one => one.Percent).Must(percent => percent is 0 or (>= 0.01 and <= 100)).WithMessage("A chance is between 0.01 and 100 percent.");
            step.RuleFor(one => one.Tries).InclusiveBetween(0, 100_000).WithMessage("The number of tries must be between 1 and 100,000.");
            step.RuleFor(one => one).Must(one => one.Percent > 0 != one.Tries > 0).WithMessage("Give each step either a chance or a number of tries.");
        });
    }
}

/// <summary>A step of a plan.</summary>
/// <param name="ItemId">What each try uses.</param>
/// <param name="Name">Its name.</param>
/// <param name="PerTry">How many each try uses.</param>
/// <param name="Percent">The chance the player gave each try, in percent; 0 when the number of tries is fixed.</param>
/// <param name="Tries">The fixed number of tries; 0 when it follows from the chance.</param>
/// <param name="DivineEach">What one cost when the plan was made.</param>
public record PlannedStep(string ItemId, string Name, int PerTry, double Percent, int Tries, double DivineEach);

[EventType("craft-planned")]
public record CraftPlanned(string League, string Goal, double BaseDivine, double StopDivine, PlannedStep[] Steps, DateTimeOffset PlannedAt, double? BuyDivine = null);
