namespace ApexPost.Admin.Services;

/// <summary>What kind of failure an API call ended with; it decides how the page shows it.</summary>
public enum ApiProblemKind
{
    /// <summary>400 with field errors: shown next to the inputs plus a summary.</summary>
    Validation = 1,

    /// <summary>400 for a business rule (no field errors): shown as an alert.</summary>
    BadRequest = 2,

    /// <summary>401: the session is over; the user is sent to the login page.</summary>
    Unauthorized = 3,

    /// <summary>403: the role does not allow the action.</summary>
    Forbidden = 4,

    /// <summary>404: the shipment does not exist.</summary>
    NotFound = 5,

    /// <summary>409: changed by someone else (version) or the tracking number is in use.</summary>
    Conflict = 6,

    /// <summary>429: too many requests.</summary>
    TooManyRequests = 7,

    /// <summary>5xx: a server error; a snackbar with the reference id.</summary>
    Server = 8,

    /// <summary>The API did not answer (down, timeout); a snackbar with the reference id.</summary>
    Network = 9,
}
