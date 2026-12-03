using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using TripExpenseTracker.Api.Common.Auth;

namespace TripExpenseTracker.Api.Features.Auth.Login;

public static class LoginEndpoint
{
    // Mapped in Program.cs (not done by this task). Route: POST /api/auth/login.
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/login", LoginAsync);
    }

    private static async Task<IResult> LoginAsync(
        LoginCommand command,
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
                .Select(error => new LoginFieldError(error.PropertyName, error.ErrorCode, error.ErrorMessage))
                .ToList();

            return Results.BadRequest(new LoginErrorResponse(errors));
        }
    }
}

// Body returned with a 400 response: one entry per failing check, each with its code and message.
public sealed record LoginErrorResponse(IReadOnlyList<LoginFieldError> Errors);

public sealed record LoginFieldError(string Field, string Code, string Message);
