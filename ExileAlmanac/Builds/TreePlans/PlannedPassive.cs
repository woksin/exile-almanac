namespace ExileAlmanac.Builds.TreePlans;

/// <summary>A passive on the route of a plan.</summary>
/// <param name="Id">Its number in the tree.</param>
/// <param name="OtherId">The number of the passive the class sees in the same spot, or 0. A code can hold either.</param>
public record PlannedPassive(int Id, int OtherId);
