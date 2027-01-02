namespace ApexPost.Infrastructure.Tracking;

/// <summary>One row of IdempotencyKeys: a request that ran, and the answer it got.</summary>
public sealed class IdempotencyKeyRecord
{
    public const int KeyLength = 64;
    public const int OwnerLength = 200;
    public const int MethodLength = 10;
    public const int PathLength = 200;
    public const int DeviceIdLength = 64;
    public const int ContentTypeLength = 100;
    public const int LocationLength = 400;

    public required string Key { get; init; }

    public required string Owner { get; init; }

    public required string Method { get; init; }

    public required string Path { get; init; }

    public string? DeviceId { get; init; }

    /// <summary>0 only inside the transaction that runs the action; nobody else ever reads that value.</summary>
    public int StatusCode { get; init; }

    public string? ContentType { get; init; }

    public string? Location { get; init; }

    public string ResponseBody { get; init; } = string.Empty;

    public required DateTime CreatedAtUtc { get; init; }
}
