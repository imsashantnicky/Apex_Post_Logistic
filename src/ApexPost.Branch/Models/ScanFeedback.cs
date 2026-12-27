namespace ApexPost.Branch.Models;

/// <summary>What the scanner page flashes after a number was read or typed.</summary>
public enum ScanFeedback
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>Green: the number was used.</summary>
    Accepted,

    /// <summary>Red: the number was refused.</summary>
    Rejected,
}
