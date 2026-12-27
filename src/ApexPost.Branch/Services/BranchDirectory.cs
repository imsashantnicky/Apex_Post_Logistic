using System.Text.Json;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>The branches that are packed into the app.</summary>
public static class BranchDirectory
{
    private const string FileName = "branches.json";

    /// <summary>Reads all branches, in the order of the file.</summary>
    /// <returns>The branches.</returns>
    public static async Task<IReadOnlyList<BranchOffice>> LoadAsync()
    {
        await using var stream = await FileSystem.OpenAppPackageFileAsync(FileName);
        return await JsonSerializer.DeserializeAsync<List<BranchOffice>>(stream, JsonSerializerOptions.Web) ?? [];
    }
}
