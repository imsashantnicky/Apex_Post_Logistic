namespace ApexPost.Branch.Models;

/// <summary>One branch of branches.json.</summary>
/// <param name="Name">The name.</param>
/// <param name="City">The city.</param>
/// <param name="Address">The street and number.</param>
/// <param name="Latitude">The latitude in degrees.</param>
/// <param name="Longitude">The longitude in degrees.</param>
public sealed record BranchOffice(string Name, string City, string Address, double Latitude, double Longitude)
{
    /// <summary>Where the branch is.</summary>
    public Location Location => new(Latitude, Longitude);
}
