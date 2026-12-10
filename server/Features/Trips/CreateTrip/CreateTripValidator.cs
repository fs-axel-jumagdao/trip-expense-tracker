using FluentValidation;

namespace TripExpenseTracker.Api.Features.Trips.CreateTrip;

// Validates the trip name rule (F2.R1). Works on the raw name: it is trimmed of surrounding spaces
// before the length is checked, and a null name counts as empty.
// CreateTripCommand (F2.T3) composes this with SetValidator on its Name property.
public sealed class CreateTripValidator : AbstractValidator<string?>
{
    public const int MaximumNameLength = 100;

    public CreateTripValidator()
    {
        RuleFor(name => name)
            .Cascade(CascadeMode.Stop)
            .Must(name => !string.IsNullOrWhiteSpace(name))
            .WithErrorCode("trip_name_required")
            .WithMessage("Enter a trip name.")
            .Must(name => name?.Trim().Length <= MaximumNameLength)
            .WithErrorCode("trip_name_too_long")
            .WithMessage("Trip names can be up to 100 characters.");
    }
}
