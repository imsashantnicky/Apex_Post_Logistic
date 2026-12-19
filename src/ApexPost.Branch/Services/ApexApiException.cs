namespace ApexPost.Branch.Services;

/// <summary>The only exception a data service throws for a failed call; view models show its error.</summary>
/// <param name="error">What went wrong, in the words of the user.</param>
/// <param name="innerException">The technical cause, if there is one.</param>
public sealed class ApexApiException(ApiError error, Exception? innerException = null)
    : Exception(error.Message, innerException)
{
    /// <summary>What went wrong, in the words of the user.</summary>
    public ApiError Error { get; } = error;
}
