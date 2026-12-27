namespace ApexPost.Branch.Models;

/// <summary>Why the scanner was opened, which decides where a scanned number goes.</summary>
public enum ScanPurpose
{
    /// <summary>Opens the shipment with that number.</summary>
    Find,

    /// <summary>Returns the number to the intake page.</summary>
    Intake,

    /// <summary>Returns the number to the dispatch bag.</summary>
    Bag,
}
