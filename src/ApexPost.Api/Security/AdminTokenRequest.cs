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

    /// <summary>Longer input is refused before any hashing work is done.</summary>
    public const int MaxLength = 128;
}
