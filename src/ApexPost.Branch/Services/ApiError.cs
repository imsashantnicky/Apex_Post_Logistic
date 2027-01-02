using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>A failed call in the words of the user, the same for both data services.</summary>
/// <param name="Kind">What went wrong.</param>
/// <param name="Message">The message to show.</param>
public sealed record ApiError(ApiErrorKind Kind, string Message)
{
    /// <summary>No messages per field.</summary>
    public static readonly IReadOnlyDictionary<string, string> NoFieldErrors =
        ReadOnlyDictionary<string, string>.Empty;

    /// <summary>
    /// For <see cref="ApiErrorKind.Validation"/>: one message per field, with the API's field names, for example
    /// "WeightKg" or "Recipient.City". Empty for every other kind.
    /// </summary>
    public IReadOnlyDictionary<string, string> FieldErrors { get; init; } = NoFieldErrors;

    /// <summary>
    /// For <see cref="ApiErrorKind.Conflict"/>: the shipment as the server has it, when that is known. It has all
    /// fields of the recipient, so it is never written to this device.
    /// </summary>
    [JsonIgnore]
    public ShipmentResponse? Current { get; init; }

    /// <summary>The messages of the fields on one line, or the message when no field is named.</summary>
    public string Details => FieldErrors.Count > 0 ? string.Join(' ', FieldErrors.Values) : Message;

    /// <summary>An error with the standard message of its kind.</summary>
    /// <param name="kind">What went wrong.</param>
    public static ApiError Of(ApiErrorKind kind) => new(kind, kind switch
    {
        ApiErrorKind.Validation => "Please correct the marked fields.",
        ApiErrorKind.Unauthorized => "Session expired",
        ApiErrorKind.Forbidden => "You don't have permission",
        ApiErrorKind.NotFound => "Shipment not found",
        ApiErrorKind.Conflict => "The shipment was changed by someone else.",
        ApiErrorKind.TooManyRequests => "Too many attempts",
        ApiErrorKind.Network => "Can't reach the server",
        _ => "Something went wrong. Please try again.",
    });
}
