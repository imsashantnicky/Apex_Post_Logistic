using ApexPost.Application.Tracking;
using ApexPost.Domain.Tracking;

namespace ApexPost.Infrastructure.Tracking;

/// <summary>Stages intakes in the scoped <see cref="TrackingDbContext"/>.</summary>
public sealed class IntakeRepository(TrackingDbContext database) : IIntakeRepository
{
    public void Add(ParcelIntake intake) => database.Intakes.Add(intake);
}
