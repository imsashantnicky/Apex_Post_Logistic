namespace ApexPost.Application.Tracking;

/// <summary>Thrown when an idempotency key comes back with another method or path (HTTP 422).</summary>
public sealed class IdempotencyKeyReusedException : Exception
{
    private const string DefaultMessage = "This Idempotency-Key was already used for another request.";

    public IdempotencyKeyReusedException()
        : base(DefaultMessage)
    {
    }

    public IdempotencyKeyReusedException(string message)
        : base(message)
    {
    }

    public IdempotencyKeyReusedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
