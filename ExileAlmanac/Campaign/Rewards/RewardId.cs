using Cratis.Concepts;

namespace ExileAlmanac.Campaign.Rewards;

/// <summary>A permanent reward in the campaign checklist.</summary>
public record RewardId(string Value) : ConceptAs<string>(Value)
{
    public static implicit operator RewardId(string value) => new(value);
}
