namespace ApexPost.Branch.Models;

/// <summary>The answer to one request for the location.</summary>
/// <param name="Location">Where the device is; null when that could not be found out.</param>
/// <param name="Milliseconds">How long it took.</param>
/// <param name="Problem">Why there is no location, in the words of the user; otherwise empty.</param>
public sealed record LocationFix(Location? Location, long Milliseconds, string Problem = "");
