using Identity.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Identity.Api.Middleware;

public sealed class IdentityExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<IdentityExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            UsernameAlreadyRegisteredException =>
                (StatusCodes.Status409Conflict, "Username already registered", "Choose a different username."),
            EmailAlreadyRegisteredException =>
                (StatusCodes.Status409Conflict, "Email already registered",
                    "Sign in or use a different email address."),
            InvalidCredentialsException =>
                (StatusCodes.Status401Unauthorized, "Invalid credentials",
                    "Check your email and password, then try again."),
            InvalidRefreshTokenException =>
                (StatusCodes.Status401Unauthorized, "Invalid refresh token",
                    "Sign in again to continue."),
            _ => (0, string.Empty, string.Empty),
        };

        if (statusCode == 0)
        {
            return false;
        }

        logger.LogInformation("Identity request rejected with status {StatusCode}", statusCode);
        httpContext.Response.StatusCode = statusCode;
        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = httpContext.Request.Path,
            },
        });
        return true;
    }
}
