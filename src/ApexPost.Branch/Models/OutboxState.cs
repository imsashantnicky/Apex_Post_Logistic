namespace ApexPost.Branch.Models;

/// <summary>Where a change of this device stands. A change that the API accepted is removed.</summary>
public enum OutboxState
{
    /// <summary>It is sent at the next opportunity.</summary>
    Waiting,

    /// <summary>The API refused it, and sending the same again would not help.</summary>
    Failed,

    /// <summary>The server has something else; the user decides which version counts.</summary>
    Conflict,
}
