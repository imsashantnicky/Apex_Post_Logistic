using System.Globalization;
using ApexPost.Application.Exceptions;

namespace ApexPost.Application.Tracking;

/// <summary>
/// Thrown when a caller changes a shipment with a version that is no longer the current one (HTTP 409). It carries
/// the shipment as the server has it now, so the caller can compare both and decide.
/// </summary>
public sealed class ShipmentVersionConflictException : ConcurrencyException
{
    public ShipmentVersionConflictException()
    {
    }

    public ShipmentVersionConflictException(string message)
        : base(message)
    {
    }

    public ShipmentVersionConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public ShipmentVersionConflictException(ShipmentView current, int expectedVersion)
        : base(MessageFor(current, expectedVersion))
    {
        Current = current;
    }

    /// <summary>The shipment as it is stored now.</summary>
    public ShipmentView? Current { get; }

    private static string MessageFor(ShipmentView current, int expectedVersion)
    {
        ArgumentNullException.ThrowIfNull(current);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"Shipment {current.TrackingNumber} was changed by someone else: the request is based on version " +
            $"{expectedVersion}, the server has version {current.Version}.");
    }
}
