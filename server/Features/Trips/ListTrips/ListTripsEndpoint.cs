using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using TripExpenseTracker.Api.Common.Auth;

namespace TripExpenseTracker.Api.Features.Trips.ListTrips;

public static class ListTripsEndpoint
{
    // Mapped by TripEndpoints under the /api/trips group (guarded by SessionGuardFilter). Route: GET /api/trips.
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("", ListTripsAsync);
    }

    public static async Task<IResult> ListTripsAsync(
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        // The session guard sets the owner's Id here for a valid session (F1.R10). Without it, treat as not logged in.
        if (httpContext.Items[SessionGuardFilter.CurrentUserIdItemKey] is not Guid ownerUserId)
        {
            return Results.Unauthorized();
        }

        var response = await sender.Send(new ListTripsQuery(ownerUserId), cancellationToken);

        return Results.Ok(response);
    }
}
