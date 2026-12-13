using System.ComponentModel.DataAnnotations;
using ApexPost.Client;

namespace ApexPost.Admin.Models;

/// <summary>
/// The create and edit form of a shipment. The attributes repeat the API's rules, so most mistakes are shown before
/// anything is sent; the API stays the authority, and its ValidationProblemDetails are shown on the same fields.
/// </summary>
public sealed class ShipmentFormModel
{
    /// <summary>The API's tracking number rule.</summary>
    public const string TrackingNumberPattern = @"^APX-\d{8}$";

    /// <summary>The API's phone rule.</summary>
    public const string PhonePattern = @"^\+?[0-9 ]{7,15}$";

    /// <summary>APX- followed by 8 digits; only for a new shipment.</summary>
    [Required]
    [RegularExpression(TrackingNumberPattern, ErrorMessage = "Tracking number must be APX- followed by 8 digits.")]
    public string TrackingNumber { get; set; } = string.Empty;

    /// <summary>Who receives the shipment.</summary>
    [Required]
    [StringLength(100)]
    public string RecipientName { get; set; } = string.Empty;

    /// <summary>The recipient's phone number.</summary>
    [Required]
    [RegularExpression(PhonePattern, ErrorMessage = "Phone must be 7 to 15 digits, optionally with + and spaces.")]
    public string RecipientPhone { get; set; } = string.Empty;

    /// <summary>The street address.</summary>
    [Required]
    [StringLength(200)]
    public string RecipientAddress { get; set; } = string.Empty;

    /// <summary>The city.</summary>
    [Required]
    [StringLength(80)]
    public string RecipientCity { get; set; } = string.Empty;

    /// <summary>The weight in kilograms.</summary>
    [Required]
    [Range(0.1, 30, ErrorMessage = "Weight must be between 0.1 and 30 kg.")]
    public double? WeightKg { get; set; }

    /// <summary>The form filled with an existing shipment, for editing.</summary>
    public static ShipmentFormModel From(ShipmentResponse shipment)
    {
        ArgumentNullException.ThrowIfNull(shipment);
        return new ShipmentFormModel
        {
            TrackingNumber = shipment.TrackingNumber,
            RecipientName = shipment.Recipient.Name,
            RecipientPhone = shipment.Recipient.Phone,
            RecipientAddress = shipment.Recipient.Address,
            RecipientCity = shipment.Recipient.City,
            WeightKg = shipment.WeightKg,
        };
    }

    /// <summary>The recipient part of a create or replace request.</summary>
    public RecipientRequest ToRecipient() => new()
    {
        Name = RecipientName.Trim(),
        Phone = RecipientPhone.Trim(),
        Address = RecipientAddress.Trim(),
        City = RecipientCity.Trim(),
    };
}
