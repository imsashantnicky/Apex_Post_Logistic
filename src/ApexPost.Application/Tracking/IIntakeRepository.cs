using ApexPost.Domain.Tracking;

namespace ApexPost.Application.Tracking;

/// <summary>Stages new intakes; <see cref="ITrackingUnitOfWork"/> commits them.</summary>
public interface IIntakeRepository
{
    void Add(ParcelIntake intake);
}
