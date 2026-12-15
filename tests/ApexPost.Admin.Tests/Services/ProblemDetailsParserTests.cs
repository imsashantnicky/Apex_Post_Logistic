using System.Diagnostics;
using ApexPost.Admin.Services;
using ApexPost.Admin.Tests.Support;

namespace ApexPost.Admin.Tests.Services;

/// <summary>How every kind of API failure becomes the message the user sees.</summary>
[Trait("Category", "Unit")]
public sealed class ProblemDetailsParserTests
{
    [Theory]
    [InlineData(401, ApiProblemKind.Unauthorized, ProblemDetailsParser.UnauthorizedMessage)]
    [InlineData(403, ApiProblemKind.Forbidden, ProblemDetailsParser.ForbiddenMessage)]
    [InlineData(404, ApiProblemKind.NotFound, ProblemDetailsParser.NotFoundMessage)]
    [InlineData(409, ApiProblemKind.Conflict, ProblemDetailsParser.ConflictMessage)]
    [InlineData(429, ApiProblemKind.TooManyRequests, ProblemDetailsParser.TooManyRequestsMessage)]
    [InlineData(500, ApiProblemKind.Server, ProblemDetailsParser.ServerMessage)]
    [InlineData(503, ApiProblemKind.Server, ProblemDetailsParser.ServerMessage)]
    public void Parse_ProblemDetailsWithStatus_ReturnsKindMessageAndTraceId(
        int status,
        ApiProblemKind kind,
        string message)
    {
        // Arrange
        var exception = ApiFailures.Problem(status, "The shipment was changed by someone else.");

        // Act
        var problem = ProblemDetailsParser.Parse(exception);

        // Assert
        Assert.Equal((kind, message), (problem.Kind, problem.Message));
        Assert.Equal("The shipment was changed by someone else.", problem.Detail);
        Assert.Equal(ApiFailures.TraceId, problem.Reference);
        Assert.Empty(problem.FieldErrors);
    }

    [Theory]
    [InlineData("Shipment APX-20000001 already exists.", ProblemDetailsParser.DuplicateMessage)]
    [InlineData(
        "Shipment APX-20000001 is Delivered and can no longer change.",
        ProblemDetailsParser.FinalStatusMessage)]
    [InlineData(
        "Shipment APX-20000001 cannot move from Delivered to InTransit; a shipment only moves forward.",
        ProblemDetailsParser.FinalStatusMessage)]
    [InlineData(
        "Shipment APX-20000001 cannot move from Failed to Delivered; a shipment only moves forward.",
        ProblemDetailsParser.FinalStatusMessage)]
    [InlineData(
        "Shipment APX-20000001 cannot move from InTransit to PickedUp; a shipment only moves forward.",
        ProblemDetailsParser.ConflictMessage)]
    [InlineData("Changed by someone else", ProblemDetailsParser.ConflictMessage)]
    public void Parse_ConflictWithDetail_ChoosesTheMessageFromTheDetail(string detail, string message)
    {
        // Arrange
        var exception = ApiFailures.Problem(409, detail);

        // Act
        var problem = ProblemDetailsParser.Parse(exception);

        // Assert
        Assert.Equal((ApiProblemKind.Conflict, message), (problem.Kind, problem.Message));
        Assert.Equal(detail, problem.Detail);
    }

    [Fact]
    public void Parse_ConflictWithoutDetail_KeepsTheGeneralConflictMessage()
    {
        // Arrange
        var exception = ApiFailures.Raw(409, string.Empty);

        // Act
        var problem = ProblemDetailsParser.Parse(exception);

        // Assert
        Assert.Equal((ApiProblemKind.Conflict, ProblemDetailsParser.ConflictMessage), (problem.Kind, problem.Message));
    }

    [Fact]
    public void Parse_ValidationProblemDetails_KeepsEveryFieldError()
    {
        // Arrange
        var exception = ApiFailures.Validation(new Dictionary<string, string[]>
        {
            ["Recipient.Name"] = ["The Name field is required."],
            ["WeightKg"] = ["Weight must be between 0.1 and 30 kg.", "Second message."],
        });

        // Act
        var problem = ProblemDetailsParser.Parse(exception);

        // Assert
        Assert.Equal(ApiProblemKind.Validation, problem.Kind);
        Assert.Equal(ProblemDetailsParser.ValidationMessage, problem.Message);
        Assert.Equal(["The Name field is required."], problem.FieldErrors["Recipient.Name"]);
        Assert.Equal(2, problem.FieldErrors["WeightKg"].Length);
        Assert.Equal(ApiFailures.TraceId, problem.Reference);
    }

    [Fact]
    public void Parse_BadRequestWithoutFieldErrors_ShowsTheBusinessRuleDetail()
    {
        // Arrange
        var exception = ApiFailures.Validation([]);
        exception.Result.Detail = "Weight must be above 0 and at most 30 kg.";

        // Act
        var problem = ProblemDetailsParser.Parse(exception);

        // Assert
        Assert.Equal(ApiProblemKind.BadRequest, problem.Kind);
        Assert.Equal("Weight must be above 0 and at most 30 kg.", problem.Message);
    }

    [Fact]
    public void Parse_UntypedApiExceptionWithJsonBody_ReadsTraceIdAndDetailFromTheBody()
    {
        // Arrange
        var exception = ApiFailures.Raw(
            502,
            """{"detail":"Upstream failed.","traceId":"0af7651916cd43dd8448eb211c80319c"}""");

        // Act
        var problem = ProblemDetailsParser.Parse(exception);

        // Assert
        Assert.Equal(ApiProblemKind.Server, problem.Kind);
        Assert.Equal("Upstream failed.", problem.Detail);
        Assert.Equal("0af7651916cd43dd8448eb211c80319c", problem.Reference);
        Assert.True(problem.IsTransient);
    }

    [Fact]
    public void Parse_NetworkFailureInsideATrace_UsesThePanelsTraceIdAsReference()
    {
        // Arrange
        using var activity = new Activity("test").SetIdFormat(ActivityIdFormat.W3C).Start();

        // Act
        var problem = ProblemDetailsParser.Parse(new HttpRequestException("Connection refused"));

        // Assert
        Assert.Equal(ApiProblemKind.Network, problem.Kind);
        Assert.Equal(ProblemDetailsParser.NetworkMessage, problem.Message);
        Assert.Equal(activity.TraceId.ToHexString(), problem.Reference);
    }

    [Fact]
    public void Parse_NotAnApiFailure_ThrowsArgumentException()
    {
        // Arrange
        var bug = new InvalidOperationException("A bug, not an API failure.");

        // Act
        var parse = () => ProblemDetailsParser.Parse(bug);

        // Assert
        var error = Assert.Throws<ArgumentException>(parse);
        Assert.Equal("exception", error.ParamName);
    }
}
