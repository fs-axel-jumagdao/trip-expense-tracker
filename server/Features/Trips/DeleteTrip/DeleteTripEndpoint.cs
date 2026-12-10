using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using TripExpenseTracker.Api.Common.Auth;

namespace TripExpenseTracker.Api.Features.Trips.DeleteTrip;

public static class DeleteTripEndpoint
{
    // Mapped by TripEndpoints under the /api/trips group (guarded by SessionGuardFilter). Route: DELETE /api/trips/{tripId}.
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapDelete("/{tripId:guid}", DeleteTripAsync);
    }

    public static async Task<IResult> DeleteTripAsync(
        Guid tripId,
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        // The session guard sets the owner's Id here for a valid session (F1.R10). Without it, treat as not logged in.
        if (httpContext.Items[SessionGuardFilter.CurrentUserIdItemKey] is not Guid ownerUserId)
        {
            return Results.Unauthorized();
        }

        var result = await sender.Send(new DeleteTripCommand(tripId, ownerUserId), cancellationToken);

        return result.Deleted ? Results.NoContent() : Results.NotFound();
    }
}
