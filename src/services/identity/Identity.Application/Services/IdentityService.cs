using System.Security.Cryptography;
using System.Text;
using Identity.Application.Abstractions;
using Identity.Application.Contracts;
using Identity.Application.Exceptions;
using Identity.Domain.Entities;

namespace Identity.Application.Services;

public sealed class IdentityService(
    IIdentityRepository repository,
    IPasswordHashingService passwordHashing,
    IAccessTokenIssuer accessTokenIssuer,
    TimeProvider timeProvider,
    TimeSpan accessTokenLifetime,
    TimeSpan refreshTokenLifetime) : IIdentityService
{
    public async Task<AuthResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var normalizedEmail = email.ToUpperInvariant();
        if (await repository.FindByNormalizedEmailAsync(normalizedEmail, cancellationToken) is not null)
        {
            throw new EmailAlreadyRegisteredException();
        }

        var now = timeProvider.GetUtcNow();
        var user = User.Create(Guid.NewGuid(), request.Name.Trim(), email, normalizedEmail, now);
        var username = request.Username?.Trim() ?? $"user_{user.Id:N}";
        if (await repository.FindByNormalizedUsernameAsync(username.ToUpperInvariant(), cancellationToken) is not null)
            throw new UsernameAlreadyRegisteredException();
        user.SetUsername(username);
        user.SetPhoneNumber(string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim());
        user.SetPasswordHash(passwordHashing.HashPassword(user, request.Password));

        var (rawToken, refreshToken) = CreateRefreshToken(user.Id, now);
        await repository.CreateUserAsync(user, refreshToken, cancellationToken);

        return CreateResponse(user, rawToken, now, refreshToken.ExpiresAt);
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var identifier = (request.Username ?? request.Email ?? string.Empty).Trim().ToUpperInvariant();
        var user = request.Username is not null && !identifier.Contains('@')
            ? await repository.FindByNormalizedUsernameAsync(identifier, cancellationToken)
            : await repository.FindByNormalizedEmailAsync(identifier, cancellationToken);
        if (!passwordHashing.VerifyPassword(user, request.Password) || user is null)
        {
            throw new InvalidCredentialsException();
        }

        var now = timeProvider.GetUtcNow();
        var (rawToken, refreshToken) = CreateRefreshToken(user.Id, now);
        await repository.AddRefreshTokenAsync(refreshToken, cancellationToken);

        return CreateResponse(user, rawToken, now, refreshToken.ExpiresAt);
    }

    public async Task<AuthResponse> RefreshAsync(
        RefreshRequest request,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var currentTokenHash = HashRefreshToken(request.RefreshToken);
        var currentToken = await repository.FindRefreshTokenAsync(currentTokenHash, cancellationToken);
        if (currentToken is null ||
            currentToken.RevokedAt is not null ||
            currentToken.ExpiresAt <= now ||
            currentToken.User is null)
        {
            throw new InvalidRefreshTokenException();
        }

        var (rawToken, replacement) = CreateRefreshToken(currentToken.UserId, now);
        if (!await repository.TryRotateRefreshTokenAsync(
                currentTokenHash,
                replacement,
                now,
                cancellationToken))
        {
            throw new InvalidRefreshTokenException();
        }

        return CreateResponse(currentToken.User, rawToken, now, replacement.ExpiresAt);
    }

    public async Task<AuthResponse> UpdateProfileAsync(
        Guid userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var username = request.Username.Trim();
        var email = request.Email.Trim().ToLowerInvariant();
        var normalizedEmail = email.ToUpperInvariant();
        if (!await repository.UpdateProfileAsync(
                userId,
                name,
                username,
                email,
                normalizedEmail,
                request.PhoneNumber,
                cancellationToken))
            throw new InvalidCredentialsException();
        var user = await repository.FindByIdAsync(userId, cancellationToken) ?? throw new InvalidCredentialsException();
        var now = timeProvider.GetUtcNow();
        var (rawToken, refreshToken) = CreateRefreshToken(userId, now);
        await repository.AddRefreshTokenAsync(refreshToken, cancellationToken);
        return CreateResponse(user, rawToken, now, refreshToken.ExpiresAt);
    }

    public async Task<UserResponse?> GetUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var user = await repository.FindByIdAsync(userId, cancellationToken);
        return user is null
            ? null
            : new UserResponse(user.Id, user.Name, user.Email, user.Username, user.PhoneNumber);
    }

    private AuthResponse CreateResponse(
        User user,
        string refreshToken,
        DateTimeOffset now,
        DateTimeOffset refreshTokenExpiresAt)
    {
        var accessToken = accessTokenIssuer.Issue(user, now, accessTokenLifetime);
        return new AuthResponse(
            ToResponse(user),
            accessToken.Token,
            "Bearer",
            refreshToken,
            (int)accessTokenLifetime.TotalSeconds,
            refreshTokenExpiresAt);
    }

    private (string RawToken, RefreshToken Entity) CreateRefreshToken(
        Guid userId,
        DateTimeOffset now)
    {
        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
        var entity = RefreshToken.Create(
            Guid.NewGuid(),
            userId,
            HashRefreshToken(rawToken),
            now,
            now.Add(refreshTokenLifetime));
        return (rawToken, entity);
    }

    private static string HashRefreshToken(string rawToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));

    private static AuthUserResponse ToResponse(User user) =>
        new(user.Id, user.Name, user.Email, user.Username, user.PhoneNumber);
}
