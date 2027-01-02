using ApexPost.Branch.Models;

namespace ApexPost.Branch.Data;

/// <summary>What the app saves once.</summary>
public interface IMetaRepository
{
    /// <summary>The saved branches, or null before the first time.</summary>
    Task<BranchList?> GetBranchesAsync();

    /// <summary>Replaces the saved branches.</summary>
    Task SaveBranchesAsync(BranchList branches);
}
