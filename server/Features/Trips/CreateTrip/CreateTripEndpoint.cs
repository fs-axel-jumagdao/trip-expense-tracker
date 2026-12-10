using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using TripExpenseTracker.Api.Common.Auth;

namespace TripExpenseTracker.Api.Features.Trips.CreateTrip;

// The request body. It carries the name only: the owner comes from the session, never from the client.
public sealed record CreateTripRequest(string? Name);

public static class CreateTripEndpoint
{
    // Mapped by TripEndpoints under the /api/trips group (guarded by SessionGuardFilter). Route: POST /api/trips.
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("", CreateTripAsync);
    }

    public static async Task<IResult> CreateTripAsync(
        CreateTripRequest request,
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        // The session guard sets the owner's Id here for a valid session (F1.R10). Without it, treat as not logged in.
        if (httpContext.Items[SessionGuardFilter.CurrentUserIdItemKey] is not Guid ownerUserId)
        {
            return Results.Unauthorized();
        }

        try
        {
            var response = await sender.Send(new CreateTripCommand(request.Name, ownerUserId), cancellationToken);

            return Results.Created($"/api/trips/{response.Id}", response);
        }
        catch (ValidationException exception)
        {
            var errors = exception.Errors
                .Select(error => new CreateTripFieldError(error.PropertyName, error.ErrorCode, error.ErrorMessage))
                .ToList();

            return Results.BadRequest(new CreateTripErrorResponse(errors));
        }
    }
}
