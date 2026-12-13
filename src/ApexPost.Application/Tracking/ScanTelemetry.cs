using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace ApexPost.Application.Tracking;

/// <summary>
/// The custom telemetry of the scan upload: the <c>ApexPost.Scans</c> activity source (one span per batch) and the
/// <c>ApexPost.Scans</c> meter with the counter <c>apexpost.scans.uploaded</c>. The counter adds every scan of a
/// batch, tagged with the batch size bucket and the result (accepted, duplicate, rejected, or failed when the whole
/// batch was refused). Tags never hold personal data. See OBSERVABILITY.md.
/// </summary>
public sealed class ScanTelemetry
{
    /// <summary>The activity source and meter name.</summary>
    public const string Name = "ApexPost.Scans";

    /// <summary>The counter name.</summary>
    public const string UploadedCounter = "apexpost.scans.uploaded";

    /// <summary>The span name of one batch upload.</summary>
    public const string UploadSpan = "scans.upload";

    /// <summary>Tag: the batch size bucket (0, 1, 2-10, 11-50, 51-100, 101+).</summary>
    public const string BatchSizeBucketTag = "apexpost.batch.size_bucket";

    /// <summary>Tag: the result of the scans counted.</summary>
    public const string ResultTag = "apexpost.result";

    /// <summary>Span tag: the number of scans in the batch.</summary>
    public const string BatchSizeTag = "apexpost.batch.size";

    /// <summary>Result values.</summary>
    public const string Accepted = "accepted";

    /// <inheritdoc cref="Accepted"/>
    public const string Duplicate = "duplicate";

    /// <inheritdoc cref="Accepted"/>
    public const string Rejected = "rejected";

    /// <inheritdoc cref="Accepted"/>
    public const string Failed = "failed";

    private static readonly ActivitySource Source = new(Name);

    private readonly Counter<long> _uploaded;

    /// <summary>Creates the meter through the host's meter factory, so tests can collect it in isolation.</summary>
    /// <param name="meters">The meter factory of the host.</param>
    public ScanTelemetry(IMeterFactory meters)
    {
        ArgumentNullException.ThrowIfNull(meters);
        _uploaded = meters.Create(Name).CreateCounter<long>(
            UploadedCounter,
            unit: "{scan}",
            description: "Scans received in upload batches, by batch size bucket and result.");
    }

    /// <summary>Starts the span of one batch; null when nobody listens to the source.</summary>
    /// <param name="batchSize">The number of scans in the batch.</param>
    public static Activity? StartUpload(int batchSize)
    {
        var activity = Source.StartActivity(UploadSpan);
        activity?.SetTag(BatchSizeTag, batchSize);
        activity?.SetTag(BatchSizeBucketTag, BucketOf(batchSize));
        return activity;
    }

    /// <summary>Counts the scans of an answered batch by result and adds the counts to the span.</summary>
    /// <param name="activity">The span of the batch, or null.</param>
    /// <param name="batchSize">The number of scans in the batch.</param>
    /// <param name="result">The service's answer.</param>
    public void RecordAnswered(Activity? activity, int batchSize, ScanUploadResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        Add(batchSize, Accepted, result.Accepted);
        Add(batchSize, Duplicate, result.DuplicatesSkipped);
        Add(batchSize, Rejected, result.Rejected.Count);
        activity?.SetTag("apexpost.scans.accepted", result.Accepted);
        activity?.SetTag("apexpost.scans.duplicates", result.DuplicatesSkipped);
        activity?.SetTag("apexpost.scans.rejected", result.Rejected.Count);
    }

    /// <summary>Counts a batch that was refused as a whole (403, 400, 404 or an error) and marks the span.</summary>
    /// <param name="activity">The span of the batch, or null.</param>
    /// <param name="batchSize">The number of scans in the batch.</param>
    /// <param name="exception">Why the batch was refused.</param>
    public void RecordFailed(Activity? activity, int batchSize, Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        Add(batchSize, Failed, batchSize);
        activity?.SetStatus(ActivityStatusCode.Error, exception.GetType().Name);
        activity?.SetTag("error.type", exception.GetType().FullName);
    }

    /// <summary>The bucket of a batch size; buckets keep the tag's cardinality small.</summary>
    /// <param name="batchSize">The number of scans in the batch.</param>
    public static string BucketOf(int batchSize) => batchSize switch
    {
        < 1 => "0",
        1 => "1",
        <= 10 => "2-10",
        <= 50 => "11-50",
        <= TrackingLimits.MaximumScansPerUpload => "51-100",
        _ => "101+",
    };

    private void Add(int batchSize, string result, int count)
    {
        if (count > 0)
        {
            _uploaded.Add(
                count,
                new KeyValuePair<string, object?>(BatchSizeBucketTag, BucketOf(batchSize)),
                new KeyValuePair<string, object?>(ResultTag, result));
        }
    }
}
