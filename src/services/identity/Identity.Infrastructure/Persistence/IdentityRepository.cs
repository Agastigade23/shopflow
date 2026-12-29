using Identity.Application.Abstractions;
using Identity.Application.Exceptions;
using Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace Identity.Infrastructure.Persistence;

public sealed class IdentityRepository(IdentityDbContext dbContext) : IIdentityRepository
{
    public Task<User?> FindByNormalizedUsernameAsync(string username, CancellationToken cancellationToken) =>
        dbContext.Users.AsNoTracking().SingleOrDefaultAsync(user => user.NormalizedUsername == username, cancellationToken);

    public Task<User?> FindByNormalizedEmailAsync(
        string normalizedEmail,
        CancellationToken cancellationToken) =>
        dbContext.Users.AsNoTracking()
            .SingleOrDefaultAsync(user => user.NormalizedEmail == normalizedEmail, cancellationToken);

    public async Task<bool> UpdateProfileAsync(
        Guid userId,
        string name,
        string username,
        string email,
        string normalizedEmail,
        string? phone,
        CancellationToken cancellationToken)
    {
        try
        {
            return await dbContext.Users.Where(user => user.Id == userId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(user => user.Name, name)
                    .SetProperty(user => user.Username, username)
                    .SetProperty(user => user.NormalizedUsername, username.ToUpperInvariant())
                    .SetProperty(user => user.Email, email)
                    .SetProperty(user => user.NormalizedEmail, normalizedEmail)
                    .SetProperty(user => user.PhoneNumber, phone), cancellationToken) == 1;
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "ux_users_normalized_username"
            })
        {
            throw new UsernameAlreadyRegisteredException();
        }
    }

    public Task<User?> FindByIdAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.Users.AsNoTracking()
            .SingleOrDefaultAsync(user => user.Id == userId, cancellationToken);

    public async Task CreateUserAsync(
        User user,
        RefreshToken refreshToken,
        CancellationToken cancellationToken)
    {
        dbContext.Users.Add(user);
        dbContext.RefreshTokens.Add(refreshToken);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsEmailUniqueViolation(exception))
        {
            throw new EmailAlreadyRegisteredException();
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "ux_users_normalized_username"
            })
        {
            throw new UsernameAlreadyRegisteredException();
        }
    }

    public async Task AddRefreshTokenAsync(
        RefreshToken refreshToken,
        CancellationToken cancellationToken)
    {
        dbContext.RefreshTokens.Add(refreshToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<RefreshToken?> FindRefreshTokenAsync(
        string tokenHash,
        CancellationToken cancellationToken) =>
        dbContext.RefreshTokens
            .Include(token => token.User)
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

    public async Task<bool> TryRotateRefreshTokenAsync(
        string currentTokenHash,
        RefreshToken replacement,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var updatedCount = await dbContext.RefreshTokens
            .Where(token =>
                token.TokenHash == currentTokenHash &&
                token.RevokedAt == null &&
                token.ExpiresAt > now)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(token => token.RevokedAt, now)
                    .SetProperty(token => token.ReplacedByTokenHash, replacement.TokenHash),
                cancellationToken);

        if (updatedCount != 1)
        {
            return false;
        }

        dbContext.RefreshTokens.Add(replacement);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    private static bool IsEmailUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "ux_users_normalized_email",
        };
}
