using ApexPost.Api.Security;
using ApexPost.Application.Settings;
using ApexPost.Infrastructure.Security;
using Microsoft.Extensions.Options;

namespace ApexPost.Api.Tests.Support;

/// <summary>
/// The fictional admin account that <see cref="ApiFactory"/> puts into the Admin section, as the setup script would.
/// The hash is made with the API's own hasher; few iterations keep the tests fast (the iteration count is stored in
/// the hash, so the API verifies it as it is).
/// </summary>
public static class TestAdmin
{
    public const string Username = "admin.test";
    public const string Password = "Admin-password-for-tests";
    private const int FastIterations = 1_000;

    public static IReadOnlyDictionary<string, string?> HostConfiguration { get; } = new Dictionary<string, string?>
    {
        [$"{AdminAccountOptions.SectionName}:{nameof(AdminAccountOptions.Username)}"] = Username,
        [$"{AdminAccountOptions.SectionName}:{nameof(AdminAccountOptions.PasswordHash)}"] =
            new Pbkdf2PasswordHasher(Options.Create(new PasswordSettings { Iterations = FastIterations }))
                .Hash(Password),
    };
}
