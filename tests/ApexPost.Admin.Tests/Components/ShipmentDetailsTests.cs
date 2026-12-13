using ApexPost.Admin.Pages;
using ApexPost.Admin.Services;
using ApexPost.Admin.Tests.Support;
using ApexPost.Client;
using Bunit;
using Moq;

namespace ApexPost.Admin.Tests.Components;

/// <summary>The details page with the API mocked: an unknown shipment and a found one with its scans.</summary>
[Trait("Category", "Unit")]
public sealed class ShipmentDetailsTests : AdminTestContext
{
    private const string Unknown = "APX-29999999";
    private const string Known = "APX-20000001";

    [Fact]
    public void Render_ApiAnswers404_ShowsShipmentNotFoundWithBackLink()
    {
        // Arrange
        Api.Setup(api => api.GetAsync(Unknown, It.IsAny<CancellationToken>()))
            .ThrowsAsync(ApiFailures.Problem(404, "No shipment has this tracking number."));
        Api.Setup(api => api.GetScansAsync(Unknown, It.IsAny<CancellationToken>()))
            .ThrowsAsync(ApiFailures.Problem(404));

        // Act
        var page = Render<ShipmentDetails>(parameters =>
            parameters.Add(component => component.TrackingNumber, Unknown));

        // Assert
        var alert = page.Find("[data-testid=problem]");
        Assert.Contains(ProblemDetailsParser.NotFoundMessage, alert.TextContent, StringComparison.Ordinal);
        Assert.Equal("shipments", alert.QuerySelector("a")?.GetAttribute("href"));
    }

    [Fact]
    public void Render_KnownShipment_ShowsRecipientStatusAndScans()
    {
        // Arrange
        Api.Setup(api => api.GetAsync(Known, It.IsAny<CancellationToken>())).ReturnsAsync(new ShipmentResponse
        {
            TrackingNumber = Known,
            Recipient = new RecipientResponse
            {
                Name = "Ava Example",
                Phone = "+44 20 7946 0101",
                Address = "12 Quay Street",
                City = "Harbour Point",
            },
            WeightKg = 2.5,
            Status = ShipmentStatus.Delivered,
            CreatedAtUtc = TestJwt.Now.UtcDateTime,
            Version = 3,
        });
        Api.Setup(api => api.GetScansAsync(Known, It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            new ScanResponse
            {
                ScanId = "scan::1",
                TrackingNumber = Known,
                ScanType = ScanType.Delivered,
                CourierId = "CR-101",
                Location = "Harbour Point",
            },
        ]);

        // Act
        var page = Render<ShipmentDetails>(parameters =>
            parameters.Add(component => component.TrackingNumber, Known));

        // Assert
        Assert.Contains("Ava Example", page.Markup, StringComparison.Ordinal);
        Assert.Contains("CR-101", page.Markup, StringComparison.Ordinal);
        Assert.Contains("is final", page.Markup, StringComparison.Ordinal);
        Assert.True(page.Find("[data-testid=delete]").HasAttribute("disabled"));
    }
}
