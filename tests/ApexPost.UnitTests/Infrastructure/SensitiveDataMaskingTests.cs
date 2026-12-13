using ApexPost.Application.Abstractions;
using ApexPost.Application.Tracking;
using ApexPost.Observability.Logging;
using ApexPost.UnitTests.Support;
using Serilog;
using Serilog.Context;

namespace ApexPost.UnitTests.Infrastructure;

/// <summary>
/// The masking rules of OBSERVABILITY.md, run through a real Serilog pipeline into an in-memory sink: whatever way a
/// secret or a recipient's personal data reaches a log event, the sink only ever sees "***".
/// </summary>
[Trait("Category", "Unit")]
public sealed class SensitiveDataMaskingTests
{
    private const string FakeToken = "eyJhbGciOiJIUzI1NiJ9.fake-courier-token";
    private const string FakePassword = "Demo-password-for-tests";
    private const string FakeApiKey = "partner-key-for-tests-123";
    private const string RecipientName = "Ava Example";
    private const string TrackingNumber = "APX-10000001";

    [Fact]
    public void Information_ObjectWithTokenPasswordApiKeyAndRecipientName_WritesOnlyMasks()
    {
        // Arrange
        var (logger, sink) = NewLogger();
        var payload = new
        {
            TrackingNumber,
            Token = FakeToken,
            Password = FakePassword,
            ApiKey = FakeApiKey,
            RecipientName,
        };

        // Act
        logger.Information("Received {@Payload}", payload);

        // Assert
        var json = sink.AsJson();
        AssertNoSecret(json);
        Assert.Contains(TrackingNumber, json, StringComparison.Ordinal);
        Assert.Equal(4, CountMasks(json));
    }

    [Fact]
    public void Information_SecretsAsTopLevelAndContextProperties_WritesOnlyMasks()
    {
        // Arrange
        var (logger, sink) = NewLogger();

        // Act
        using (LogContext.PushProperty("Authorization", "Bearer " + FakeToken))
        {
            logger.ForContext("X-Api-Key", FakeApiKey)
                .Information("Login {Email} with {Password}", "clerk1.br001@apexpost.test", FakePassword);
        }

        // Assert
        var json = sink.AsJson();
        AssertNoSecret(json);
        Assert.DoesNotContain("clerk1.br001@apexpost.test", json, StringComparison.Ordinal);
        Assert.Equal(4, CountMasks(json));
    }

    [Fact]
    public void Information_NestedSecretsInDictionaryAndList_AreMaskedToo()
    {
        // Arrange
        var (logger, sink) = NewLogger();
        var headers = new Dictionary<string, object>
        {
            ["Authorization"] = "Bearer " + FakeToken,
            ["X-Api-Key"] = FakeApiKey,
            ["Accept"] = "application/json",
        };

        // Act
        var batches = new[] { new { AccessToken = FakeToken } };
        logger.Information("Headers {@Headers} and batches {@Batches}", headers, batches);

        // Assert
        var json = sink.AsJson();
        AssertNoSecret(json);
        Assert.Contains("application/json", json, StringComparison.Ordinal);
        Assert.Equal(3, CountMasks(json));
    }

    [Fact]
    public void Information_ShipmentCommandMarkedSensitive_IsNeverLoggedWhole()
    {
        // Arrange
        var (logger, sink) = NewLogger();
        var command = new ShipmentCommand(RecipientName, "+44 20 7946 0101", "12 Quay Street", "Harbour Point", 2.5m);

        // Act
        logger.Information("Creating {@Command}", command);

        // Assert
        var json = sink.AsJson();
        Assert.DoesNotContain(RecipientName, json, StringComparison.Ordinal);
        Assert.DoesNotContain("+44 20 7946 0101", json, StringComparison.Ordinal);
        Assert.DoesNotContain("12 Quay Street", json, StringComparison.Ordinal);
        Assert.Contains("Harbour Point", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Information_GenericNameMarkedWithAttribute_IsMasked()
    {
        // Arrange
        var (logger, sink) = NewLogger();

        // Act
        logger.Information("Recipient {@Recipient}", new MarkedRecipient { Name = RecipientName, City = "Northgate" });

        // Assert
        var json = sink.AsJson();
        Assert.DoesNotContain(RecipientName, json, StringComparison.Ordinal);
        Assert.Contains("Northgate", json, StringComparison.Ordinal);
        Assert.Equal(1, CountMasks(json));
    }

    [Theory]
    [InlineData("Authorization", true)]
    [InlineData("X-Api-Key", true)]
    [InlineData("partnerApiKey", true)]
    [InlineData("refresh_token", true)]
    [InlineData("SigningKey", true)]
    [InlineData("ConnectionString", true)]
    [InlineData("RecipientEmail", true)]
    [InlineData("TrackingNumber", false)]
    [InlineData("CourierId", false)]
    [InlineData("CorrelationId", false)]
    [InlineData("RecipientCity", false)]
    public void IsSensitive_PropertyName_MatchesTheNeverLoggedList(string name, bool expected)
    {
        // Arrange
        // Act
        var sensitive = SensitiveNames.IsSensitive(name);

        // Assert
        Assert.Equal(expected, sensitive);
    }

    private static (ILogger Logger, InMemorySink Sink) NewLogger()
    {
        var sink = new InMemorySink();
        var logger = new LoggerConfiguration()
            .Enrich.FromLogContext()
            .ApplyApexPolicies()
            .WriteTo.Sink(sink)
            .CreateLogger();
        return (logger, sink);
    }

    private static void AssertNoSecret(string json)
    {
        Assert.DoesNotContain(FakeToken, json, StringComparison.Ordinal);
        Assert.DoesNotContain(FakePassword, json, StringComparison.Ordinal);
        Assert.DoesNotContain(FakeApiKey, json, StringComparison.Ordinal);
        Assert.DoesNotContain(RecipientName, json, StringComparison.Ordinal);
    }

    private static int CountMasks(string json) =>
        json.Split($"\"{SensitiveNames.Mask}\"", StringSplitOptions.None).Length - 1;

    [SensitiveData]
    private sealed class MarkedRecipient
    {
        [SensitiveData]
        public string Name { get; init; } = string.Empty;

        public string City { get; init; } = string.Empty;
    }
}
