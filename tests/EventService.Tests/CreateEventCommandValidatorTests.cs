using EventService.Application.Commands.CreateEvent;
using FluentValidation.TestHelper;
using Xunit;

namespace EventService.Tests.Application;

public sealed class CreateEventCommandValidatorTests
{
    private readonly CreateEventCommandValidator _validator = new();

    [Fact]
    public void Should_HaveErrors_WhenDateIsNotFuture_AndZonesAreMissing()
    {
        var command = new CreateEventCommand(
            "Evento actual",
            DateTimeOffset.UtcNow.AddMinutes(-5),
            "Bogota",
            []);

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Date)
            .WithErrorMessage("La fecha del evento debe ser futura.");
        result.ShouldHaveValidationErrorFor(x => x.Zones)
            .WithErrorMessage("Debes registrar al menos una zona.");
    }

    [Fact]
    public void Should_NotHaveErrors_ForValidCommand()
    {
        var command = new CreateEventCommand(
            "Festival QA",
            DateTimeOffset.UtcNow.AddDays(30),
            "Bogota",
            [new CreateZoneRequest("General", 90, 150)]);

        var result = _validator.TestValidate(command);

        result.ShouldNotHaveAnyValidationErrors();
    }
}
