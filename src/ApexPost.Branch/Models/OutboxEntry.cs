using System.Text.Json;
using System.Text.Json.Serialization;
using ApexPost.Branch.Services;

namespace ApexPost.Branch.Models;

/// <summary>One change that the API doesn't have yet.</summary>
public sealed record OutboxEntry
{
    /// <summary>How a payload is written: property names and enums like the API expects them.</summary>
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Also the idempotency key, so the API does a repeated request only once.</summary>
    public required Guid Id { get; init; }

    /// <summary>Who made the change. Only this user sends it, because a key belongs to one user of the API.</summary>
    public required string UserName { get; init; }

    /// <summary>What kind of change it is.</summary>
    public required OutboxOperation Operation { get; init; }

    /// <summary>The shipment it is about.</summary>
    public required string TrackingNumber { get; init; }

    /// <summary>The request for the API as JSON.</summary>
    public required string Payload { get; init; }

    /// <summary>When the change was made; the oldest is sent first.</summary>
    public required DateTime CreatedAtUtc { get; init; }

    /// <summary>Where it stands.</summary>
    public OutboxState State { get; init; }

    /// <summary>How often sending it failed.</summary>
    public int Attempts { get; init; }

    /// <summary>Why the last attempt failed; null before the first one.</summary>
    public ApiError? LastError { get; init; }

    /// <summary>When to try again; null when nothing has failed.</summary>
    public DateTime? NextAttemptAtUtc { get; init; }

    /// <summary>What the server had at a conflict; null when it could not be read.</summary>
    public CachedShipment? ServerShipment { get; init; }

    /// <summary>A new change.</summary>
    /// <param name="userName">Who made it.</param>
    /// <param name="operation">What kind of change it is.</param>
    /// <param name="trackingNumber">The shipment.</param>
    /// <param name="request">The request for the API.</param>
    public static OutboxEntry New<TRequest>(
        string userName,
        OutboxOperation operation,
        string trackingNumber,
        TRequest request) => new()
    {
        Id = Guid.NewGuid(),
        UserName = userName,
        Operation = operation,
        TrackingNumber = trackingNumber,
        Payload = JsonSerializer.Serialize(request, Json),
        CreatedAtUtc = DateTime.UtcNow,
    };

    /// <summary>The request in <see cref="Payload"/>.</summary>
    public TRequest Read<TRequest>() => JsonSerializer.Deserialize<TRequest>(Payload, Json)
        ?? throw new JsonException("The payload of the outbox entry is empty.");

    /// <summary>The same entry with another request.</summary>
    /// <param name="request">The request.</param>
    public OutboxEntry With<TRequest>(TRequest request) =>
        this with { Payload = JsonSerializer.Serialize(request, Json) };

    /// <summary>
    /// Whether a later change has to wait for this one. Changes of one shipment keep their order; an intake depends
    /// only on the creation of its shipment.
    /// </summary>
    /// <param name="later">The later change.</param>
    public bool Blocks(OutboxEntry later)
    {
        ArgumentNullException.ThrowIfNull(later);
        return later.TrackingNumber == TrackingNumber
            && (Operation, later.Operation) switch
            {
                (OutboxOperation.CreateShipment, _) => true,
                (OutboxOperation.ChangeStatus, OutboxOperation.ChangeStatus) => true,
                _ => false,
            };
    }
}
