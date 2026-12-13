using ApexPost.Admin.Components;
using ApexPost.Admin.Models;
using ApexPost.Admin.Services;
using ApexPost.Admin.Tests.Support;
using Bunit;

namespace ApexPost.Admin.Tests.Components;

/// <summary>
/// The shipment form shows the API's answers where the user looks: field errors of a ValidationProblemDetails next to
/// the inputs and in the summary, and a 409 as "Changed by someone else – reload".
/// </summary>
[Trait("Category", "Unit")]
public sealed class ShipmentFormTests : AdminTestContext
{
    [Fact]
    public void Submit_ApiAnswersValidationProblemDetails_ShowsFieldErrorsNextToInputsAndInSummary()
    {
        // Arrange
        var form = Render<ShipmentForm>(parameters => parameters
            .Add(component => component.Model, ValidForm())
            .Add(component => component.IsNew, true)
            .Add(component => component.OnSubmit, _ => throw ApiFailures.Validation(new Dictionary<string, string[]>
            {
                ["Recipient.Name"] = ["Recipient name is already used for another test parcel."],
                ["WeightKg"] = ["Weight must be between 0.1 and 30 kg."],
            })));

        // Act
        form.Find("form").Submit();

        // Assert
        var fieldErrors = form.FindAll(".mud-input-helper-text").Select(element => element.TextContent).ToList();
        Assert.Contains(fieldErrors, text => text.Contains("already used", StringComparison.Ordinal));
        Assert.Contains(fieldErrors, text => text.Contains("between 0.1 and 30", StringComparison.Ordinal));
        var summary = form.Find(".validation-errors").TextContent;
        Assert.Contains("already used", summary, StringComparison.Ordinal);
        var alert = form.Find("[data-testid=problem]").TextContent;
        Assert.Contains(ProblemDetailsParser.ValidationMessage, alert, StringComparison.Ordinal);
    }

    [Fact]
    public void Submit_ApiAnswers409_ShowsChangedBySomeoneElse()
    {
        // Arrange
        var form = Render<ShipmentForm>(parameters => parameters
            .Add(component => component.Model, ValidForm())
            .Add(component => component.OnSubmit, _ => throw ApiFailures.Problem(409, "Changed by someone else.")));

        // Act
        form.Find("form").Submit();

        // Assert
        var alert = form.Find("[data-testid=problem]").TextContent;
        Assert.Contains("Changed by someone else – reload.", alert, StringComparison.Ordinal);
        Assert.False(form.Find("[data-testid=save]").HasAttribute("disabled"));
    }

    [Fact]
    public void Submit_InvalidWeight_ShowsTheClientRuleWithoutCallingTheApi()
    {
        // Arrange
        var calls = 0;
        var model = ValidForm();
        model.WeightKg = 45;
        var form = Render<ShipmentForm>(parameters => parameters
            .Add(component => component.Model, model)
            .Add(component => component.IsNew, true)
            .Add(component => component.OnSubmit, _ =>
            {
                calls++;
                return Task.CompletedTask;
            }));

        // Act
        form.Find("form").Submit();

        // Assert
        Assert.Equal(0, calls);
        Assert.Contains("Weight must be between 0.1 and 30 kg.", form.Markup, StringComparison.Ordinal);
    }

    private static ShipmentFormModel ValidForm() => new()
    {
        TrackingNumber = "APX-30000001",
        RecipientName = "Ava Example",
        RecipientPhone = "+44 20 7946 0101",
        RecipientAddress = "12 Quay Street",
        RecipientCity = "Harbour Point",
        WeightKg = 2.5,
    };
}
