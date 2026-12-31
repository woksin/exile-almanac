using ExileAlmanac.Atlas.Waystones.Listing;

namespace ExileAlmanac.Atlas.Waystones.Removing;

/// <summary>Takes a rule off the player's list.</summary>
/// <param name="RuleId">The rule.</param>
[Command]
public record RemoveWaystoneRule(WaystoneRuleId RuleId)
{
    public Result<WaystoneRuleRemoved, ValidationResult> Handle(WaystoneRule? rule) => rule is not null
        ? new WaystoneRuleRemoved()
        : ValidationResult.Error("This rule was already removed.", [nameof(RuleId)]);
}

[EventType("waystone-rule-removed")]
public record WaystoneRuleRemoved;
