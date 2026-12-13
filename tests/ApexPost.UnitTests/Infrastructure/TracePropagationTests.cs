using System.Text;
using ApexPost.Application.Tracking;
using ApexPost.Observability.Telemetry;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Trace;

namespace ApexPost.UnitTests.Infrastructure;

/// <summary>
/// The rule for every outgoing call (the Admin panel's HttpClient to the API, OBSERVABILITY.md section 6): a client
/// from IHttpClientFactory in a container with <see cref="ApexTelemetry.AddApexTelemetry"/> sends the W3C
/// <c>traceparent</c> of the current trace, so the API's spans join the caller's trace. The request is captured from
/// an in-memory connection (no network), so the header is the one SocketsHttpHandler really writes.
/// </summary>
[Trait("Category", "Unit")]
public sealed class TracePropagationTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SendAsync_InsideATraceWithApexTelemetry_SendsTheW3CTraceparentOfThatTrace()
    {
        // Arrange
        var wire = new RecordingConnection();
        var services = new ServiceCollection();
        services.AddApexTelemetry(new ConfigurationBuilder().Build(), "ApexPost.Admin.Tests");
        services.AddHttpClient("api").ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
        {
            ConnectCallback = (_, _) => ValueTask.FromResult<Stream>(wire),
        });
        await using var provider = services.BuildServiceProvider();
        _ = provider.GetRequiredService<TracerProvider>();
        var client = provider.GetRequiredService<IHttpClientFactory>().CreateClient("api");
        using var parent = ScanTelemetry.StartUpload(batchSize: 1);
        Assert.NotNull(parent);

        // Act
        using var response = await client.GetAsync(new Uri("http://api.apexpost.test/api/v2/shipments"), Ct);

        // Assert
        Assert.True(response.IsSuccessStatusCode);
        Assert.Contains(
            $"traceparent: 00-{parent.TraceId.ToHexString()}-",
            wire.Request,
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>An in-memory connection: records what the client writes and answers 200 with no body.</summary>
    private sealed class RecordingConnection : Stream
    {
        private readonly StringBuilder _written = new();
        private readonly MemoryStream _answer = new(Encoding.ASCII.GetBytes(
            "HTTP/1.1 200 OK\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"));

        public string Request => _written.ToString();

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => true;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush()
        {
            // Nothing is buffered.
        }

        public override int Read(byte[] buffer, int offset, int count) => _answer.Read(buffer, offset, count);

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(_answer.Read(buffer.Span));

        public override void Write(byte[] buffer, int offset, int count) =>
            _written.Append(Encoding.ASCII.GetString(buffer, offset, count));

        public override ValueTask WriteAsync(
            ReadOnlyMemory<byte> buffer,
            CancellationToken cancellationToken = default)
        {
            _written.Append(Encoding.ASCII.GetString(buffer.Span));
            return ValueTask.CompletedTask;
        }

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _answer.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
