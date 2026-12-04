using FluentValidation;
using MediatR;

namespace TripExpenseTracker.Api.Features.Trips.CreateTrip;

public sealed record CreateTripCommand(
    string? Name,
    Guid OwnerUserId
) : IRequest<CreateTripResponse>;

// A null name is rejected here with trip_name_required. The Cascade Stop keeps CreateTripValidator from
// seeing a null name, so each failure is reported once. The trip name rules (F2.R1) live in CreateTripValidator.
public sealed class CreateTripCommandValidator : AbstractValidator<CreateTripCommand>
{
    public CreateTripCommandValidator()
    {
        RuleFor(x => x.Name)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithErrorCode("trip_name_required")
            .WithMessage("Enter a trip name.")
            .SetValidator(new CreateTripValidator());
    }
}
