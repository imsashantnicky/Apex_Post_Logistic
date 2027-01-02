using System.Text.Json;
using ApexPost.Branch.Data;
using ApexPost.Branch.Models;

namespace ApexPost.Branch.Services;

/// <summary>
/// The branches, read from the database. The API has no list of branches, so they come from branches.json in the app
/// and are saved again when a new version of the app starts.
/// </summary>
/// <param name="meta">Keeps the branches.</param>
public sealed class BranchService(IMetaRepository meta)
{
    private const string FileName = "branches.json";

    /// <summary>All branches, in the order of the file.</summary>
    public async Task<BranchList> LoadAsync()
    {
        var version = AppInfo.Current.VersionString;
        if (await meta.GetBranchesAsync() is { } saved && saved.Source == version)
        {
            return saved;
        }

        await using var stream = await FileSystem.OpenAppPackageFileAsync(FileName);
        var offices = await JsonSerializer.DeserializeAsync<List<BranchOffice>>(stream, JsonSerializerOptions.Web);
        var branches = new BranchList(offices ?? [], DateTime.UtcNow, version);
        await meta.SaveBranchesAsync(branches);
        return branches;
    }
}
