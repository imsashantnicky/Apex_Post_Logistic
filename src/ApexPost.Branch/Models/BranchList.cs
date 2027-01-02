namespace ApexPost.Branch.Models;

/// <summary>The branches that are saved on this device.</summary>
/// <param name="Offices">The branches.</param>
/// <param name="UpdatedAtUtc">When they were saved.</param>
/// <param name="Source">The version of the app they came with.</param>
public sealed record BranchList(IReadOnlyList<BranchOffice> Offices, DateTime UpdatedAtUtc, string Source);
