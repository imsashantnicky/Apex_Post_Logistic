using System.Text.Json.Serialization;
using ApexPost.Client;

namespace ApexPost.Branch.Models;

/// <summary>
/// The part of a shipment that is kept on this device. It has no phone number, no address and only the initials of the
/// recipient, because the database is not encrypted and the device can be lost.
/// </summary>
/// <param name="TrackingNumber">The tracking number.</param>
/// <param name="Status">The status in the API.</param>
/// <param name="City">The city of the recipient.</param>
/// <param name="WeightKg">The weight.</param>
/// <param name="Version">The version of the shipment in the API; <see cref="NotSent"/> before it is there.</param>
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
    /// <summary>The version of a shipment that was created on this device and is not in the API yet.</summary>
    public const int NotSent = 0;

    /// <summary>A status that was chosen on this device and waits to be sent; null when there is none.</summary>
    public ShipmentStatus? PendingStatus { get; init; }

    /// <summary>The status to show.</summary>
    [JsonIgnore]
    public ShipmentStatus ShownStatus => PendingStatus ?? Status;

    /// <summary>Whether the API doesn't have this shipment yet.</summary>
    [JsonIgnore]
    public bool IsOnlyHere => Version == NotSent;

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

    /// <summary>The same fields of a shipment that is created on this device.</summary>
    /// <param name="request">The new shipment.</param>
    /// <param name="savedAtUtc">When it was created.</param>
    public static CachedShipment From(CreateShipmentRequest request, DateTime savedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(request);
        return new CachedShipment(
            request.TrackingNumber,
            ShipmentStatus.Created,
            request.Recipient?.City ?? string.Empty,
            request.WeightKg ?? 0,
            NotSent,
            InitialsOf(request.Recipient?.Name ?? string.Empty),
            savedAtUtc);
    }

    /// <summary>The initials of a name.</summary>
    /// <param name="name">The full name.</param>
    public static string InitialsOf(string name) => string.Join(' ', (name ?? string.Empty)
        .Split(' ', StringSplitOptions.RemoveEmptyEntries)
        .Select(part => $"{char.ToUpperInvariant(part[0])}."));

    /// <summary>This copy with the status that waits to be sent, if there is one.</summary>
    /// <param name="pending">The waiting status by tracking number.</param>
    public CachedShipment WithPending(IReadOnlyDictionary<string, ShipmentStatus> pending)
    {
        ArgumentNullException.ThrowIfNull(pending);
        ShipmentStatus? waiting = pending.TryGetValue(TrackingNumber, out var status) ? status : null;
        return this with { PendingStatus = waiting == Status ? null : waiting };
    }

    /// <summary>The saved copy in the shape the pages show; the phone number and the address are null.</summary>
    public ShipmentResponse ToResponse() => new()
    {
        TrackingNumber = TrackingNumber,
        Status = ShownStatus,
        WeightKg = WeightKg,
        Version = Version,
        Recipient = new RecipientResponse { Name = RecipientInitials, City = City, Phone = null!, Address = null! },
    };

    /// <summary>
    /// The shown shipment with the newer values of this copy. The fields that are not kept stay as they were shown.
    /// </summary>
    /// <param name="shown">What is on the screen.</param>
    /// <returns>The same object when this copy has nothing newer.</returns>
    public ShipmentResponse ApplyTo(ShipmentResponse shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        var hasNothingNewer = shown.Version > Version || (shown.Version == Version && shown.Status == ShownStatus);
        return hasNothingNewer ? shown : new ShipmentResponse
        {
            TrackingNumber = TrackingNumber,
            Status = ShownStatus,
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
