using ApexPost.Client;

namespace ApexPost.Branch.Models;

/// <summary>
/// The part of a shipment that is kept on this device. It has no phone number, no address and only the initials of the
/// recipient, because the database is not encrypted and the device can be lost.
/// </summary>
/// <param name="TrackingNumber">The tracking number.</param>
/// <param name="Status">The status.</param>
/// <param name="City">The city of the recipient.</param>
/// <param name="WeightKg">The weight.</param>
/// <param name="Version">The version of the shipment in the API.</param>
/// <param name="RecipientInitials">For example "A. E.".</param>
/// <param name="SavedAtUtc">When the API sent it.</param>
public sealed record CachedShipment(
    string TrackingNumber,
    ShipmentStatus Status,
    string City,
    double WeightKg,
    int Version,
    string RecipientInitials,
    DateTime SavedAtUtc)
{
    /// <summary>Keeps the allowed fields of an answer of the API.</summary>
    /// <param name="shipment">The answer.</param>
    /// <param name="savedAtUtc">When it arrived.</param>
    public static CachedShipment From(ShipmentResponse shipment, DateTime savedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(shipment);
        return new CachedShipment(
            shipment.TrackingNumber,
            shipment.Status,
            shipment.Recipient.City,
            shipment.WeightKg,
            shipment.Version,
            InitialsOf(shipment.Recipient.Name),
            savedAtUtc);
    }

    /// <summary>The initials of a name.</summary>
    /// <param name="name">The full name.</param>
    public static string InitialsOf(string name) => string.Join(' ', (name ?? string.Empty)
        .Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Select(part => $"{char.ToUpperInvariant(part[0])}."));

    /// <summary>The saved copy in the shape the pages show; the phone number and the address are null.</summary>
    public ShipmentResponse ToResponse() => new()
    {
        TrackingNumber = TrackingNumber,
        Status = Status,
        WeightKg = WeightKg,
        Version = Version,
        Recipient = new RecipientResponse { Name = RecipientInitials, City = City, Phone = null!, Address = null! },
    };

    /// <summary>
    /// The shown shipment with the newer values of this copy. The fields that are not kept stay as they were shown.
    /// </summary>
    /// <param name="shown">What is on the screen.</param>
    /// <returns>The same object when it is not older than this copy.</returns>
    public ShipmentResponse ApplyTo(ShipmentResponse shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        return shown.Version >= Version ? shown : new ShipmentResponse
        {
            TrackingNumber = TrackingNumber,
            Status = Status,
            WeightKg = WeightKg,
            Version = Version,
            CreatedAtUtc = shown.CreatedAtUtc,
            LatestScan = shown.LatestScan,
            Recipient = new RecipientResponse
            {
                Name = shown.Recipient.Name,
                Phone = shown.Recipient.Phone,
                Address = shown.Recipient.Address,
                City = City,
            },
        };
    }
}
