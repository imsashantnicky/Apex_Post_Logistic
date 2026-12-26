namespace ApexPost.Branch.Models;

/// <summary>A photo that was just saved for an intake.</summary>
/// <param name="FileName">Its name in the intake folder.</param>
/// <param name="Bytes">Its size.</param>
/// <param name="OriginalBytes">The size of the full-size original, when that was kept to compare; otherwise null.</param>
public sealed record IntakePhoto(string FileName, long Bytes, long? OriginalBytes);
