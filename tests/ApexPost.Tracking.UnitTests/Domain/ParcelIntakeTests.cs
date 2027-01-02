using ApexPost.Domain.Common;
using ApexPost.Domain.Tracking;
using ApexPost.Tracking.UnitTests.Support;

namespace ApexPost.Tracking.UnitTests.Domain;

/// <summary>The rules of an intake, which hold for every caller and not only for the API.</summary>
[Trait("Category", "Unit")]
public sealed class ParcelIntakeTests
{
    private static readonly IntakeDetails Valid = new(
        TestData.TrackingNumber,
        IntakeCondition.Good,
        "  Dented.  ",
        90,
        -180,
        0,
        TestData.Now,
        Guid.Parse("3f2504e0-4f89-41d3-9a0c-0305e82c3301"));

    [Fact]
    public void Record_ValuesAtTheLimits_AreAccepted()
    {
        // Act
        var intake = ParcelIntake.Record(Valid, TestData.Now);

        // Assert
        Assert.Equal("Dented.", intake.Notes);
        Assert.Equal(90, intake.Latitude);
        Assert.Equal(-180, intake.Longitude);
        Assert.Equal(0, intake.AccuracyMetres);
    }

    public static TheoryData<IntakeDetails, string> Invalid => new()
    {
        { Valid with { TrackingNumber = "APX-1" }, "Tracking number must be APX- followed by 8 digits." },
        { Valid with { Condition = 0 }, "Condition '0' is not valid." },
        { Valid with { Latitude = null }, "A location needs both a latitude and a longitude." },
        { Valid with { Longitude = null }, "A location needs both a latitude and a longitude." },
        { Valid with { Latitude = 90.0001 }, "Latitude must be between -90 and 90." },
        { Valid with { Latitude = double.NaN }, "Latitude must be between -90 and 90." },
        { Valid with { Longitude = -180.0001 }, "Longitude must be between -180 and 180." },
        { Valid with { AccuracyMetres = -0.1 }, "Accuracy must be 0 or more." },
        { Valid with { DeviceId = Guid.Empty }, "Device id is required." },
        { Valid with { Notes = new string('x', 501) }, "Notes must be at most 500 characters." },
    };

    [Theory]
    [MemberData(nameof(Invalid))]
    public void Record_InvalidField_ThrowsDomainException(IntakeDetails details, string message)
    {
        // Act
        var exception = Assert.Throws<DomainException>(() => ParcelIntake.Record(details, TestData.Now));

        // Assert
        Assert.Equal(message, exception.Message);
    }
}
