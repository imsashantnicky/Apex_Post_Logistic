namespace ApexPost.Branch.Models;

/// <summary>How many parcels were received in one condition.</summary>
/// <param name="Condition">The condition.</param>
/// <param name="Count">The number of parcels.</param>
public sealed record ConditionCount(IntakeCondition Condition, int Count);
