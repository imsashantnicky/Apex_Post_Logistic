using System.ComponentModel.DataAnnotations;
using ApexPost.Application.Abstractions;

namespace ApexPost.Api.Security;

/// <summary>The body of POST /dev/admin-token. Never logged whole: the password is masked.</summary>
[SensitiveData]
public sealed class AdminTokenRequest
{
    /// <summary>The admin user name.</summary>
    [Required]
    [StringLength(MaxLength)]
    public string? Username { get; init; }

    /// <summary>The admin password.</summary>
    [Required]
    [StringLength(MaxLength)]
    public string? Password { get; init; }

    /// <summary>True for an app that stays signed in: the answer then also has a refresh token.</summary>
    public bool IncludeRefreshToken { get; init; }

    /// <summary>Longer input is refused before any hashing work is done.</summary>
    public const int MaxLength = 128;
}
