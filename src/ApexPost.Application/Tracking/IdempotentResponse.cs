namespace ApexPost.Application.Tracking;

/// <summary>The answer to an idempotent request, as it was sent the first time.</summary>
/// <param name="StatusCode">The HTTP status.</param>
/// <param name="ContentType">The media type of the body, or null without a body.</param>
/// <param name="Location">The Location header of a created resource, or null.</param>
/// <param name="Body">The body; empty when there is none.</param>
public sealed record IdempotentResponse(int StatusCode, string? ContentType, string? Location, string Body)
{
    private const int FirstServerError = 500;

    /// <summary>A server error says nothing final about the action, so it is not kept and may be tried again.</summary>
    public bool IsFinal => StatusCode < FirstServerError;
}
