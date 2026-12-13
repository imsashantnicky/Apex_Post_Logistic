#:property PublishAot=false
#:project ../src/ApexPost.Infrastructure/ApexPost.Infrastructure.csproj
// PublishAot is on by default for file-based apps and would pull in the ILCompiler package, which NuGet audit flags.
// Stores the Development admin account of POST /dev/admin-token in the API's user-secrets: Admin:Username and
// Admin:PasswordHash. The hash is made with the API's own Pbkdf2PasswordHasher (PBKDF2-SHA256, 600 000 iterations,
// random salt), so the API verifies it as it is. The password is read without echo and is never written anywhere in
// clear text, not even on a command line.
// Usage (from the repository root):
//   dotnet run scripts/setup-admin-secret.cs                 asks for user name and password, stores both secrets
//   dotnet run scripts/setup-admin-secret.cs -- --hash-only  prints the hash only, for a manual user-secrets set
using System.Diagnostics;
using System.Text;
using ApexPost.Application.Settings;
using ApexPost.Infrastructure.Security;
using Microsoft.Extensions.Options;

const string ApiProject = "src/ApexPost.Api/ApexPost.Api.csproj";
var hashOnly = args.Contains("--hash-only", StringComparer.Ordinal);
var settings = new PasswordSettings();

if (!File.Exists(ApiProject))
{
    await Console.Error.WriteLineAsync($"Run this from the repository root: {ApiProject} was not found.");
    return 2;
}

var username = hashOnly ? null : Ask("Admin user name: ", hidden: false);
if (!hashOnly && string.IsNullOrWhiteSpace(username))
{
    await Console.Error.WriteLineAsync("The user name must not be empty.");
    return 2;
}

var password = Ask($"Admin password (at least {settings.MinimumLength} characters): ", hidden: true);
if (password.Length < settings.MinimumLength || password != Ask("Repeat the password: ", hidden: true))
{
    await Console.Error.WriteLineAsync("The password is too short or the two entries differ. Nothing was stored.");
    return 2;
}

var hash = new Pbkdf2PasswordHasher(Options.Create(settings)).Hash(password);
if (hashOnly)
{
    Console.WriteLine(hash);
    return 0;
}

foreach (var (key, value) in new[] { ("Admin:Username", username!.Trim()), ("Admin:PasswordHash", hash) })
{
    if (!await SetSecretAsync(key, value))
    {
        await Console.Error.WriteLineAsync($"dotnet user-secrets could not store {key}.");
        return 1;
    }
}

Console.WriteLine("Stored Admin:Username and Admin:PasswordHash in the user-secrets of ApexPost.Api.");
return 0;

// Reads one line; with hidden, nothing is echoed. Redirected input (a pipe) is read as it is.
static string Ask(string prompt, bool hidden)
{
    Console.Write(prompt);
    if (!hidden || Console.IsInputRedirected)
    {
        return Console.ReadLine() ?? string.Empty;
    }

    var text = new StringBuilder();
    for (var key = Console.ReadKey(intercept: true);
        key.Key != ConsoleKey.Enter;
        key = Console.ReadKey(intercept: true))
    {
        if (key.Key == ConsoleKey.Backspace && text.Length > 0)
        {
            text.Length--;
        }
        else if (!char.IsControl(key.KeyChar))
        {
            text.Append(key.KeyChar);
        }
    }

    Console.WriteLine();
    return text.ToString();
}

// Runs dotnet user-secrets with an argument list (no shell), so the values are never parsed or echoed by a shell.
static async Task<bool> SetSecretAsync(string key, string value)
{
    var start = new ProcessStartInfo("dotnet") { RedirectStandardOutput = true };
    foreach (var argument in new[] { "user-secrets", "set", key, value, "--project", ApiProject })
    {
        start.ArgumentList.Add(argument);
    }

    using var process = Process.Start(start) ?? throw new InvalidOperationException("dotnet could not be started.");
    await process.StandardOutput.ReadToEndAsync();
    await process.WaitForExitAsync();
    return process.ExitCode == 0;
}
