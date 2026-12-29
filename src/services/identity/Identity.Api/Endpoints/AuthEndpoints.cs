using System.Security.Claims;
using Identity.Application.Abstractions;
using Identity.Application.Contracts;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Identity.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var auth = endpoints.MapGroup("/auth").WithTags("Identity");

        auth.MapPost(
                "/register",
                async Task<Created<AuthResponse>>(
                    RegisterRequest request,
                    IIdentityService identity,
                    CancellationToken cancellationToken) =>
                {
                    var response = await identity.RegisterAsync(request, cancellationToken);
                    return TypedResults.Created("/api/identity/auth/me", response);
                })
            .WithName("Register")
            .WithSummary("Register an account")
            .WithDescription("Creates an account and issues access and refresh tokens.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        auth.MapPost(
                "/login",
                async Task<Ok<AuthResponse>>(
                    LoginRequest request,
                    IIdentityService identity,
                    CancellationToken cancellationToken) =>
                {
                    var response = await identity.LoginAsync(request, cancellationToken);
                    return TypedResults.Ok(response);
                })
            .WithName("Login")
            .WithSummary("Sign in")
            .WithDescription("Validates credentials and issues access and refresh tokens.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        auth.MapPost(
                "/refresh",
                async Task<Ok<AuthResponse>>(
                    RefreshRequest request,
                    IIdentityService identity,
                    CancellationToken cancellationToken) =>
                {
                    var response = await identity.RefreshAsync(request, cancellationToken);
                    return TypedResults.Ok(response);
                })
            .WithName("RefreshTokens")
            .WithSummary("Rotate refresh token")
            .WithDescription("Revokes the submitted refresh token and issues a new token pair.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        auth.MapPut(
                "/profile",
                async Task<Results<Ok<AuthResponse>, UnauthorizedHttpResult>>(
                    ClaimsPrincipal principal,
                    UpdateProfileRequest request,
                    IIdentityService identity,
                    CancellationToken cancellationToken) =>
                {
                    if (!Guid.TryParse(principal.FindFirst("sub")?.Value, out var userId))
                    {
                        return TypedResults.Unauthorized();
                    }

                    var response = await identity.UpdateProfileAsync(userId, request, cancellationToken);
                    return TypedResults.Ok(response);
                })
            .RequireAuthorization()
            .WithName("UpdateProfile")
            .WithSummary("Update the authenticated account")
            .WithDescription("Updates the account name, username, and phone number.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status409Conflict);

        auth.MapGet(
                "/me",
                async Task<Results<Ok<UserResponse>, UnauthorizedHttpResult, NotFound>>(
                    ClaimsPrincipal principal,
                    IIdentityService identity,
                    CancellationToken cancellationToken) =>
                {
                    if (!Guid.TryParse(principal.FindFirst("sub")?.Value, out var userId))
                    {
                        return TypedResults.Unauthorized();
                    }

                    var user = await identity.GetUserAsync(userId, cancellationToken);
                    return user is null ? TypedResults.NotFound() : TypedResults.Ok(user);
                })
            .RequireAuthorization()
            .WithName("GetCurrentUser")
            .WithSummary("Get the current account")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoints;
    }
}
