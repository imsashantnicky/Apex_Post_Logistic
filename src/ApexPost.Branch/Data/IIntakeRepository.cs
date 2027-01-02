using ApexPost.Branch.Models;

namespace ApexPost.Branch.Data;

/// <summary>The intakes made on this device.</summary>
public interface IIntakeRepository
{
    /// <summary>Every intake, the earliest first.</summary>
    Task<IReadOnlyList<IntakeRecord>> GetAllAsync();

    /// <summary>The intakes of one parcel, the earliest first.</summary>
    Task<IReadOnlyList<IntakeRecord>> GetOfParcelAsync(string trackingNumber);

    /// <summary>The intakes in a period, the earliest first.</summary>
    Task<IReadOnlyList<IntakeRecord>> GetBetweenAsync(DateTime fromUtc, DateTime beforeUtc);

    /// <summary>Saves the intakes under these ids, all of them or none.</summary>
    Task SaveAsync(IReadOnlyDictionary<string, IntakeRecord> intakes);

    /// <summary>Calls back after an intake changed until the result is disposed.</summary>
    IDisposable Watch(Action changed);
}
