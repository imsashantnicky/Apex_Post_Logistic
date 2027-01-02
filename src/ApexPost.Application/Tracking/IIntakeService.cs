using ApexPost.Domain.Tracking;

namespace ApexPost.Application.Tracking;

/// <summary>Records the parcels a branch receives at the counter.</summary>
public interface IIntakeService
{
    /// <summary>
    /// Stores one intake of an existing shipment. An unknown tracking number is a wrong field of the request, so it
    /// throws <see cref="Exceptions.ValidationFailedException"/> (400).
    /// </summary>
    Task<ParcelIntake> RecordAsync(IntakeDetails details, CancellationToken cancellationToken);
}
