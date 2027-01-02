namespace ApexPost.Application.Tracking;

/// <summary>A request that must take effect only once, however often it is sent.</summary>
/// <param name="Owner">The signed-in user; two users never share a key.</param>
/// <param name="Key">The key the client chose for this one action.</param>
/// <param name="Method">The HTTP method.</param>
/// <param name="Path">The path of the request.</param>
/// <param name="DeviceId">The device that sent it, or null.</param>
public sealed record IdempotentRequest(string Owner, string Key, string Method, string Path, string? DeviceId);
