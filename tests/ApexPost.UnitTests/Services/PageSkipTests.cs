using ApexPost.Application.DTOs;
using ApexPost.Application.Tracking;

namespace ApexPost.UnitTests.Services;

/// <summary>
/// DEBUGGING-LOG.md D-1: the row offset of a page, (page - 1) * size, must never wrap around. Before the fix it was
/// int arithmetic, so page 42949674 with size 50 became a negative OFFSET and SQL Server refused the query (500).
/// Now it stops at int.MaxValue, which simply returns an empty page.
/// </summary>
[Trait("Category", "Unit")]
public sealed class PageSkipTests
{
    [Theory]
    [InlineData(1, 50, 0)]
    [InlineData(2, 50, 50)]
    [InlineData(42_949_673, 50, 2_147_483_600)]
    [InlineData(42_949_674, 50, int.MaxValue)]
    [InlineData(int.MaxValue, 50, int.MaxValue)]
    public void ShipmentListFilterSkip_PageAroundTheIntLimit_IsNeverNegative(int page, int pageSize, int expected)
    {
        // Arrange
        var filter = new ShipmentListFilter(page, pageSize, Status: null, City: null);

        // Act
        var skip = filter.Skip;

        // Assert
        Assert.Equal(expected, skip);
    }

    [Theory]
    [InlineData(1, 100, 0)]
    [InlineData(21_474_837, 100, 2_147_483_600)]
    [InlineData(21_474_838, 100, int.MaxValue)]
    [InlineData(int.MaxValue, 100, int.MaxValue)]
    public void PageRequestSkip_PageAroundTheIntLimit_IsNeverNegative(int number, int size, int expected)
    {
        // Arrange
        var page = new PageRequest(number, size);

        // Act
        var skip = page.Skip;

        // Assert
        Assert.Equal(expected, skip);
    }
}
