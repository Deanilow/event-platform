using FluentValidation;

namespace EventService.Application.Commands.CreateEvent;

public sealed class CreateEventCommandValidator : AbstractValidator<CreateEventCommand>
{
    public CreateEventCommandValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre del evento es obligatorio.")
            .MaximumLength(200).WithMessage("El nombre del evento no puede superar los 200 caracteres.");

        RuleFor(x => x.Date)
            .GreaterThan(DateTimeOffset.UtcNow).WithMessage("La fecha del evento debe ser futura.");

        RuleFor(x => x.Location)
            .NotEmpty().WithMessage("La ubicacion es obligatoria.")
            .MaximumLength(500).WithMessage("La ubicacion no puede superar los 500 caracteres.");

        RuleFor(x => x.Zones)
            .NotEmpty().WithMessage("Debes registrar al menos una zona.");

        RuleForEach(x => x.Zones).ChildRules(zone =>
        {
            zone.RuleFor(z => z.Name)
                .NotEmpty().WithMessage("El nombre de la zona es obligatorio.")
                .MaximumLength(100).WithMessage("El nombre de la zona no puede superar los 100 caracteres.");

            zone.RuleFor(z => z.Price)
                .GreaterThanOrEqualTo(0).WithMessage("El precio no puede ser negativo.");

            zone.RuleFor(z => z.Capacity)
                .GreaterThan(0).WithMessage("La capacidad debe ser mayor que cero.");
        });
    }
}
