namespace ApexPost.Branch.Models;

/// <summary>The condition of a parcel when it is received.</summary>
public enum IntakeCondition
{
    /// <summary>Nothing is wrong with it.</summary>
    Good,

    /// <summary>The parcel is damaged.</summary>
    Damaged,

    /// <summary>The parcel is wet.</summary>
    Wet,

    /// <summary>The parcel has been opened.</summary>
    Opened,
}
