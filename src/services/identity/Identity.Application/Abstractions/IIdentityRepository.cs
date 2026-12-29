using Identity.Domain.Entities;

namespace Identity.Application.Abstractions;

public interface IIdentityRepository
{
    Task<User?> FindByNormalizedUsernameAsync(string username, CancellationToken cancellationToken);
    Task<User?> FindByNormalizedEmailAsync(string normalizedEmail, CancellationToken cancellationToken);

    Task<bool> UpdateProfileAsync(
        Guid userId,
        string name,
        string username,
        string email,
        string normalizedEmail,
        string? phone,
        CancellationToken cancellationToken);
    Task<User?> FindByIdAsync(Guid userId, CancellationToken cancellationToken);

    Task CreateUserAsync(User user, RefreshToken refreshToken, CancellationToken cancellationToken);

    Task AddRefreshTokenAsync(RefreshToken refreshToken, CancellationToken cancellationToken);

    Task<RefreshToken?> FindRefreshTokenAsync(string tokenHash, CancellationToken cancellationToken);

    Task<bool> TryRotateRefreshTokenAsync(
        string currentTokenHash,
        RefreshToken replacement,
        DateTimeOffset now,
        CancellationToken cancellationToken);
}
