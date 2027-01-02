using ApexPost.Branch.Models;
using Couchbase.Lite;
using Couchbase.Lite.Query;

namespace ApexPost.Branch.Data;

/// <summary>The intakes collection. Photos are files; a document has only the name of its photo.</summary>
/// <param name="database">The database.</param>
public sealed class IntakeRepository(CouchbaseDatabase database) : IIntakeRepository
{
    internal const string TrackingNumber = "trackingNumber";

    private const string ReceivedAtUtc = "receivedAtUtc";
    private const string Condition = "condition";
    private const string Notes = "notes";
    private const string PhotoFile = "photoFile";
    private const string Latitude = "latitude";
    private const string Longitude = "longitude";
    private const string AccuracyMetres = "accuracyMetres";

    /// <inheritdoc />
    public Task<IReadOnlyList<IntakeRecord>> GetAllAsync() => FindAsync(string.Empty, new Parameters());

    /// <inheritdoc />
    public Task<IReadOnlyList<IntakeRecord>> GetOfParcelAsync(string trackingNumber) => FindAsync(
        "WHERE trackingNumber = $number",
        new Parameters().SetString("number", trackingNumber));

    /// <inheritdoc />
    public Task<IReadOnlyList<IntakeRecord>> GetBetweenAsync(DateTime fromUtc, DateTime beforeUtc) => FindAsync(
        "WHERE receivedAtUtc >= $earliest AND receivedAtUtc < $before",
        new Parameters()
            .SetString("earliest", DocumentTime.ToText(fromUtc))
            .SetString("before", DocumentTime.ToText(beforeUtc)));

    /// <inheritdoc />
    public Task SaveAsync(IReadOnlyDictionary<string, IntakeRecord> intakes) => database.RunInTransactionAsync(
        CollectionNames.Intakes,
        saved =>
        {
            foreach (var (id, intake) in intakes)
            {
                saved.Save(Write(id, intake));
            }
        });

    /// <inheritdoc />
    public IDisposable Watch(Action changed) => database.Watch(CollectionNames.Intakes, _ => changed());

    // The filter is fixed text from this class; the values are parameters.
    private Task<IReadOnlyList<IntakeRecord>> FindAsync(string filter, Parameters parameters) =>
        database.RunAsync<IReadOnlyList<IntakeRecord>>(CollectionNames.Intakes, intakes =>
        {
            using var query = intakes.CreateQuery($"SELECT META().id FROM intakes {filter} ORDER BY receivedAtUtc");
            query.Parameters = parameters;
            return
            [
                .. query.Execute()
                    .Select(row => intakes.GetDocument(row.GetString(0) ?? string.Empty))
                    .OfType<Document>()
                    .Select(Read),
            ];
        });

    private static IntakeRecord Read(Document document) => new()
    {
        TrackingNumber = document.GetString(TrackingNumber) ?? string.Empty,
        ReceivedAtUtc = DocumentTime.Parse(document.GetString(ReceivedAtUtc)),
        Condition = Enum.Parse<IntakeCondition>(document.GetString(Condition) ?? string.Empty),
        Notes = document.GetString(Notes) ?? string.Empty,
        PhotoFile = document.GetString(PhotoFile),
        Latitude = ReadNumber(document, Latitude),
        Longitude = ReadNumber(document, Longitude),
        AccuracyMetres = ReadNumber(document, AccuracyMetres),
    };

    private static double? ReadNumber(Document document, string key) =>
        document.GetValue(key) is null ? null : document.GetDouble(key);

    internal static MutableDocument Write(string id, IntakeRecord intake) => new(id, new Dictionary<string, object?>
    {
        [TrackingNumber] = intake.TrackingNumber,
        [ReceivedAtUtc] = DocumentTime.ToText(intake.ReceivedAtUtc),
        [Condition] = intake.Condition.ToString(),
        [Notes] = intake.Notes,
        [PhotoFile] = intake.PhotoFile,
        [Latitude] = intake.Latitude,
        [Longitude] = intake.Longitude,
        [AccuracyMetres] = intake.AccuracyMetres,
    });
}
