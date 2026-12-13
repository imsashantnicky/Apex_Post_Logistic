namespace ApexPost.Application.Abstractions;

/// <summary>
/// Marks data that must never reach a log in clear text. On a class it says "this type carries personal or secret
/// data": the logging policy never writes it whole, only with its sensitive members replaced by <c>***</c>. On a
/// property or record parameter it marks that member as sensitive even when its name looks harmless (such as
/// <c>Name</c> inside a recipient). Names like Password, Token or ApiKey are masked without the attribute.
/// See OBSERVABILITY.md, "Never logged".
/// </summary>
[AttributeUsage(
    AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Property | AttributeTargets.Parameter,
    Inherited = true)]
public sealed class SensitiveDataAttribute : Attribute;
