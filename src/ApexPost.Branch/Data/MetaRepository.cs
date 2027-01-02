using ApexPost.Branch.Models;
using Couchbase.Lite;

namespace ApexPost.Branch.Data;

/// <summary>The meta collection.</summary>
/// <param name="database">The database.</param>
public sealed class MetaRepository(CouchbaseDatabase database) : IMetaRepository
{
    private const string BranchesId = "branches";
    private const string Offices = "offices";
    private const string UpdatedAtUtc = "updatedAtUtc";
    private const string Source = "source";
    private const string Name = "name";
    private const string City = "city";
    private const string Address = "address";
    private const string Latitude = "latitude";
    private const string Longitude = "longitude";

    /// <inheritdoc />
    public Task<BranchList?> GetBranchesAsync() => database.RunAsync(
        CollectionNames.Meta,
        meta => meta.GetDocument(BranchesId) is { } document ? Read(document) : null);

    /// <inheritdoc />
    public Task SaveBranchesAsync(BranchList branches) => database.RunInTransactionAsync(
        CollectionNames.Meta,
        meta => meta.Save(new MutableDocument(BranchesId, new Dictionary<string, object?>
        {
            [UpdatedAtUtc] = DocumentTime.ToText(branches.UpdatedAtUtc),
            [Source] = branches.Source,
            [Offices] = branches.Offices.Select(Write).ToList(),
        })));

    private static Dictionary<string, object?> Write(BranchOffice office) => new()
    {
        [Name] = office.Name,
        [City] = office.City,
        [Address] = office.Address,
        [Latitude] = office.Latitude,
        [Longitude] = office.Longitude,
    };

    private static BranchList Read(Document document)
    {
        IEnumerable<object?> offices = document.GetArray(Offices) ?? Enumerable.Empty<object?>();
        return new BranchList(
            [.. offices.OfType<DictionaryObject>().Select(Read)],
            DocumentTime.Parse(document.GetString(UpdatedAtUtc)),
            document.GetString(Source) ?? string.Empty);
    }

    private static BranchOffice Read(DictionaryObject office) => new(
        office.GetString(Name) ?? string.Empty,
        office.GetString(City) ?? string.Empty,
        office.GetString(Address) ?? string.Empty,
        office.GetDouble(Latitude),
        office.GetDouble(Longitude));
}
