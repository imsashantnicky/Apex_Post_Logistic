using System.ComponentModel.DataAnnotations;
using ApexPost.Application.Abstractions;

namespace ApexPost.Api.Security;

/// <summary>The body of POST /dev/refresh-token and POST /dev/refresh-token/revoke. Never logged.</summary>
[SensitiveData]
public sealed class RefreshTokenRequest
{
    /// <summary>The refresh token of the last answer.</summary>
    [Required]
    [StringLength(MaxLength)]
    public string? RefreshToken { get; init; }

    /// <summary>Longer input is refused before the database is asked.</summary>
    public const int MaxLength = 128;
}
