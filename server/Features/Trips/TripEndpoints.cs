using Microsoft.AspNetCore.Routing;
using TripExpenseTracker.Api.Common.Auth;
using TripExpenseTracker.Api.Features.Trips.CreateTrip;
using TripExpenseTracker.Api.Features.Trips.DeleteTrip;
using TripExpenseTracker.Api.Features.Trips.GetTrip;
using TripExpenseTracker.Api.Features.Trips.ListTrips;

namespace TripExpenseTracker.Api.Features.Trips;

// F1.R10, F2.AC10: every trip endpoint sits in one group that runs SessionGuardFilter first,
// so a request without a valid session gets 401 before any trip handler runs.
public static class TripEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var trips = app.MapGroup("/api/trips")
            .AddEndpointFilter<SessionGuardFilter>();

        CreateTripEndpoint.Map(trips);
        ListTripsEndpoint.Map(trips);
        DeleteTripEndpoint.Map(trips);
        GetTripEndpoint.Map(trips);
    }
}
