namespace ApexPost.Branch.Models;

/// <summary>A branch and how far away it is.</summary>
/// <param name="Office">The branch.</param>
/// <param name="Metres">The distance in a straight line; null while the location of the device is unknown.</param>
public sealed record BranchDistance(BranchOffice Office, double? Metres);
