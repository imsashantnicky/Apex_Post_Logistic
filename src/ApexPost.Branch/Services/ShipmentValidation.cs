using System.Text.RegularExpressions;
using ApexPost.Branch.Models;
using ApexPost.Client;

namespace ApexPost.Branch.Services;

/// <summary>
/// Checks a request like the API does, with the field names and messages of its 400. The in-memory service answers with
/// it, and the CSV import shows mistakes before anything is sent. The API still checks every request itself.
/// </summary>
internal static partial class ShipmentValidation
{
    private const int MaximumPageSize = 50;

    /// <summary>Checks the body of a create call.</summary>
    public static void Check(CreateShipmentRequest request)
    {
        var errors = new Dictionary<string, string>();
        CheckText(errors, "TrackingNumber", request.TrackingNumber);
        if (!string.IsNullOrWhiteSpace(request.TrackingNumber) && !TrackingNumber().IsMatch(request.TrackingNumber))
        {
            errors["TrackingNumber"] = "Tracking number must be APX- followed by 8 digits, e.g. APX-20000001.";
        }

        CheckRecipient(errors, request.Recipient);
        CheckWeight(errors, request.WeightKg);
        ThrowIfAny(errors);
    }

    /// <summary>Checks the body of an update call.</summary>
    public static void Check(UpdateShipmentRequest request)
    {
        var errors = new Dictionary<string, string>();
        CheckRecipient(errors, request.Recipient);
        CheckWeight(errors, request.WeightKg);
        ThrowIfAny(errors);
    }

    /// <summary>Checks the page number and size of a list call.</summary>
    public static void Check(ShipmentQuery query)
    {
        var errors = new Dictionary<string, string>();
        if (query.Page < 1)
        {
            errors["page"] = $"The field page must be between 1 and {int.MaxValue}.";
        }

        if (query.PageSize is < 1 or > MaximumPageSize)
        {
            errors["pageSize"] = $"The field pageSize must be between 1 and {MaximumPageSize}.";
        }

        ThrowIfAny(errors);
    }

    private static void CheckRecipient(Dictionary<string, string> errors, RecipientRequest? recipient)
    {
        if (recipient is null)
        {
            errors["Recipient"] = "The Recipient field is required.";
            return;
        }

        CheckText(errors, "Recipient.Name", recipient.Name, maximumLength: 100);
        CheckText(errors, "Recipient.Phone", recipient.Phone);
        CheckText(errors, "Recipient.Address", recipient.Address, maximumLength: 200);
        CheckText(errors, "Recipient.City", recipient.City, maximumLength: 80);
        if (!string.IsNullOrWhiteSpace(recipient.Phone) && !Phone().IsMatch(recipient.Phone))
        {
            errors["Recipient.Phone"] =
                "Phone must be 7 to 15 digits or spaces, optionally starting with +, e.g. +44 20 7946 0101.";
        }
    }

    private static void CheckText(
        Dictionary<string, string> errors,
        string field,
        string? value,
        int maximumLength = int.MaxValue)
    {
        var name = field[(field.LastIndexOf('.') + 1)..];
        if (string.IsNullOrWhiteSpace(value))
        {
            errors[field] = $"The {name} field is required.";
        }
        else if (value.Length > maximumLength)
        {
            errors[field] = $"The field {name} must be a string with a maximum length of {maximumLength}.";
        }
    }

    private static void CheckWeight(Dictionary<string, string> errors, double? weightKg)
    {
        if (weightKg is not (>= 0.1 and <= 30))
        {
            errors["WeightKg"] = "Weight must be between 0.1 and 30 kg.";
        }
    }

    private static void ThrowIfAny(Dictionary<string, string> errors)
    {
        if (errors.Count > 0)
        {
            throw new ApexApiException(ApiError.Of(ApiErrorKind.Validation) with { FieldErrors = errors });
        }
    }

    [GeneratedRegex(@"^APX-[0-9]{8}\z")]
    private static partial Regex TrackingNumber();

    [GeneratedRegex(@"^\+?[0-9 ]{7,15}\z")]
    private static partial Regex Phone();
}
