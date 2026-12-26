namespace ApexPost.Branch.Models;

/// <summary>The parcels received on one day, with the totals.</summary>
/// <param name="Day">The day, in the time zone of this device.</param>
/// <param name="Intakes">The intakes of that day, the earliest first.</param>
public sealed record DayReport(DateOnly Day, IReadOnlyList<IntakeRecord> Intakes)
{
    /// <summary>The number of parcels in every condition, also when it is zero.</summary>
    public IReadOnlyList<ConditionCount> Conditions { get; } =
        [.. Enum.GetValues<IntakeCondition>().Select(condition =>
            new ConditionCount(condition, Intakes.Count(intake => intake.Condition == condition)))];

    /// <summary>The number of intakes with a photo.</summary>
    public int WithPhoto { get; } = Intakes.Count(intake => intake.PhotoFile is not null);

    /// <summary>The number of intakes with a location.</summary>
    public int WithLocation { get; } = Intakes.Count(intake => intake.Location is not null);
}
