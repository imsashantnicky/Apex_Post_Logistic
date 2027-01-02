using ApexPost.Branch.Converters;
using ApexPost.Client;

namespace ApexPost.Branch.Models;

/// <summary>A change that needs a decision of the user, in words.</summary>
/// <param name="Entry">The change.</param>
public sealed record OutboxProblem(OutboxEntry Entry)
{
    /// <summary>Whether the server has another version, instead of having refused the change.</summary>
    public bool IsConflict => Entry.State == OutboxState.Conflict;

    /// <summary>What kind of change it is and for which shipment.</summary>
    public string Title => Entry.Operation switch
    {
        OutboxOperation.CreateShipment => $"New shipment {Entry.TrackingNumber}",
        OutboxOperation.ChangeStatus => $"Status of {Entry.TrackingNumber}",
        _ => $"Intake of {Entry.TrackingNumber}",
    };

    /// <summary>The answer of the API.</summary>
    public string Reason => Entry.LastError?.Details ?? string.Empty;

    /// <summary>The version of this device.</summary>
    public string Mine => Entry.Operation switch
    {
        OutboxOperation.CreateShipment => Describe(
            CachedShipment.From(Entry.Read<CreateShipmentRequest>(), Entry.CreatedAtUtc)),
        OutboxOperation.ChangeStatus => DescribeStatus(Entry.Read<UpdateStatusRequest>()),
        _ => $"Condition: {Entry.Read<CreateIntakeRequest>().Condition}",
    };

    /// <summary>The version of the server.</summary>
    public string Server => Entry.ServerShipment is { } server
        ? $"{Describe(server)}, version {server.Version}"
        : "Could not be read";

    /// <summary>The button that gives up the change.</summary>
    public string DiscardText => IsConflict ? "Keep server" : "Remove";

    /// <summary>The button that sends it again.</summary>
    public string SendAgainText => IsConflict ? "Send mine again" : "Send again";

    private static string DescribeStatus(UpdateStatusRequest request) =>
        $"{StatusToTextConverter.TextOf(request.Status)}, based on version {request.Version}";

    private static string Describe(CachedShipment shipment) =>
        $"{StatusToTextConverter.TextOf(shipment.Status)}, {shipment.RecipientInitials}, {shipment.City}, "
        + $"{shipment.WeightKg:F2} kg";
}
