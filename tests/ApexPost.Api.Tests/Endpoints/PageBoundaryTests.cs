using System.Net;
using System.Text.Json;
using ApexPost.Api.Tests.Support;

namespace ApexPost.Api.Tests.Endpoints;

/// <summary>
/// DEBUGGING-LOG.md D-1, end to end on SQL Server: a page number whose offset passes int.MaxValue used to wrap to a
/// negative OFFSET and answer 500. Any page the API accepts (1 to int.MaxValue) now answers 200; past the end the
/// page is simply empty.
/// </summary>
[Trait("Category", "Integration")]
public sealed class PageBoundaryTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(42_949_673)]
    [InlineData(42_949_674)]
    [InlineData(int.MaxValue)]
    public async Task ListShipments_PageNumberAtTheIntLimit_Returns200WithAnEmptyPage(int page)
    {
        // Arrange
        using var client = factory.CreateClient();

        // Act
        using var response = await client.GetAsync($"{ApiClient.V2Shipments}?page={page}&pageSize=50", Ct);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        Assert.Equal(0, body.RootElement.GetProperty("items").GetArrayLength());
        Assert.Equal(page, body.RootElement.GetProperty("page").GetInt32());
    }
}
