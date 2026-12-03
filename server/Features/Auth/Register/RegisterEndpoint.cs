using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using TripExpenseTracker.Api.Common.Auth;

namespace TripExpenseTracker.Api.Features.Auth.Register;

public static class RegisterEndpoint
{
    // Mapped in Program.cs (not done by this task). Route: POST /api/auth/register.
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/register", RegisterAsync);
    }

    private static async Task<IResult> RegisterAsync(
        RegisterCommand command,
        ISender sender,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await sender.Send(command, cancellationToken);

            // F1.R8: the session lasts 7 days. The token is sent only as a cookie, never in the body.
            httpContext.Response.Cookies.Append("session", result.SessionToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = DateTimeOffset.UtcNow + SessionExpiryRule.SessionLifetime,
            });

            return Results.Ok(result.Response);
        }
        catch (ValidationException exception)
        {
            var errors = exception.Errors
                .Select(error => new RegisterFieldError(error.PropertyName, error.ErrorCode, error.ErrorMessage))
                .ToList();

            return Results.BadRequest(new RegisterErrorResponse(errors));
        }
    }
}
