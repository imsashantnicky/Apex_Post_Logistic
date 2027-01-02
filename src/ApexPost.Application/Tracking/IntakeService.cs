using ApexPost.Application.Exceptions;
using ApexPost.Domain.Tracking;

namespace ApexPost.Application.Tracking;

/// <summary>The intake use case: checks the shipment, applies the domain rules and commits once.</summary>
public sealed class IntakeService(
    ITrackingQueries shipments,
    IIntakeRepository intakes,
    ITrackingUnitOfWork unitOfWork,
    TimeProvider time) : IIntakeService
{
    public async Task<ParcelIntake> RecordAsync(IntakeDetails details, CancellationToken cancellationToken)
    {
        var intake = ParcelIntake.Record(details, time.GetUtcNow().UtcDateTime);
        if (await shipments.FindAsync(intake.TrackingNumber, cancellationToken).ConfigureAwait(false) is null)
        {
            throw new ValidationFailedException(
                "trackingNumber",
                $"Shipment {intake.TrackingNumber} does not exist.");
        }

        intakes.Add(intake);
        await unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return intake;
    }
}
