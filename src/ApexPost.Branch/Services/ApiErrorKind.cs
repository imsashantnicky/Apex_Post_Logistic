namespace ApexPost.Branch.Services;

/// <summary>The ways a call to the API can fail, as far as the app treats them differently.</summary>
public enum ApiErrorKind
{
    /// <summary>Any other answer.</summary>
    Unknown,

    /// <summary>400: one or more fields are not valid.</summary>
    Validation,

    /// <summary>401: wrong credentials, or the session has ended.</summary>
    Unauthorized,

    /// <summary>403: the role does not allow the action.</summary>
    Forbidden,

    /// <summary>404: no such shipment.</summary>
    NotFound,

    /// <summary>409: a duplicate, or the status does not allow the change.</summary>
    Conflict,

    /// <summary>429: too many sign-in attempts.</summary>
    TooManyRequests,

    /// <summary>The API did not answer.</summary>
    Network,

    /// <summary>5xx: an error inside the API; the same request can succeed later.</summary>
    Server,
}
