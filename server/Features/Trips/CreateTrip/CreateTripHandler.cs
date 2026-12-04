using FluentValidation;
using MediatR;
using TripExpenseTracker.Api.Common.Auth;
using TripExpenseTracker.Api.Persistence;
using TripExpenseTracker.Api.Persistence.Entities;

namespace TripExpenseTracker.Api.Features.Trips.CreateTrip;

// Failed checks are raised as FluentValidation's ValidationException, so each carries its field and code.
// The endpoint maps them to the 400 response with the codes from the spec's States & errors table.
public sealed class CreateTripHandler : IRequestHandler<CreateTripCommand, CreateTripResponse>
{
    private readonly AppDbContext _dbContext;
    private readonly IClock _clock;
    private readonly IValidator<CreateTripCommand> _validator;

    public CreateTripHandler(
        AppDbContext dbContext,
        IClock clock,
        IValidator<CreateTripCommand> validator)
    {
        _dbContext = dbContext;
        _clock = clock;
        _validator = validator;
    }

    public async Task<CreateTripResponse> Handle(CreateTripCommand request, CancellationToken cancellationToken)
    {
        var validation = await _validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            throw new ValidationException(validation.Errors);
        }

        // F2.R1: the name is saved trimmed. The validator has already rejected a null name.
        var trip = new Trip
        {
            Id = Guid.NewGuid(),
            Name = request.Name!.Trim(),
            OwnerUserId = request.OwnerUserId,
            CreatedAt = _clock.UtcNow,
            CreatedBy = request.OwnerUserId.ToString(),
        };

        // F2.AC4: duplicate names are allowed, so no duplicate check runs here.
        _dbContext.Trips.Add(trip);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new CreateTripResponse(trip.Id, trip.Name, trip.CreatedAt);
    }
}
