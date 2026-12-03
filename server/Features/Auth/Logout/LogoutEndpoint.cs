using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace TripExpenseTracker.Api.Features.Auth.Logout;

public static class LogoutEndpoint
{
    // Mapped in Program.cs (not done by this task). Route: POST /api/auth/logout.
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/logout", LogoutAsync);
    }

    private static async Task<IResult> LogoutAsync(
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var sessionToken = httpContext.Request.Cookies["session"];
        var result = await sender.Send(new LogoutCommand(sessionToken), cancellationToken);

        // The client's cookie is cleared whatever the outcome, so a stale cookie is never kept.
        httpContext.Response.Cookies.Delete("session", new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
        });

        // No live session: 401, the same outcome the session guard (F1.R10) returns for a request without a session.
        return result.SessionEnded ? Results.NoContent() : Results.Unauthorized();
    }
}
