
using FluentValidation;

namespace VotacionesResidenciales.Application.Features.Inmuebles.Commands.ActualizarInmueble
{
    public class ActualizarInmuebleCommandValidator
        : AbstractValidator<ActualizarInmuebleCommand>
    {
        public ActualizarInmuebleCommandValidator()
        {
            RuleFor(x => x.Id)
                .NotEmpty()
                .WithMessage("El Id es requerido.");

            RuleFor(x => x.ConjuntoId)
                .NotEmpty()
                .WithMessage("El conjunto es requerido.");

            RuleFor(x => x.Coeficiente)
                .GreaterThan(0)
                .WithMessage("El coeficiente debe ser mayor a cero.")
                .LessThanOrEqualTo(100)
                .WithMessage("El coeficiente no puede ser mayor a 100.");

            RuleFor(x => x.Torre)
                .MaximumLength(20)
                .WithMessage("La torre no puede superar 20 caracteres.")
                .When(x => !string.IsNullOrWhiteSpace(x.Torre));

            RuleFor(x => x.Piso)
                .MaximumLength(10)
                .WithMessage("El piso no puede superar 10 caracteres.")
                .When(x => !string.IsNullOrWhiteSpace(x.Piso));
        }
    }
}
