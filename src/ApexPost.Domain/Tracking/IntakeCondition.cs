namespace ApexPost.Domain.Tracking;

/// <summary>The condition of a parcel when a branch receives it.</summary>
public enum IntakeCondition
{
    /// <summary>Nothing is wrong with it.</summary>
    Good = 1,

    /// <summary>The parcel is damaged.</summary>
    Damaged = 2,

    /// <summary>The parcel is wet.</summary>
    Wet = 3,

    /// <summary>The parcel has been opened.</summary>
    Opened = 4,
}
