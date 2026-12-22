using Identity.Application.Abstractions;
using Identity.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Identity.Infrastructure.Security;

public sealed class PasswordHashingService : IPasswordHashingService
{
    private readonly PasswordHasher<User> _hasher = new();
    private readonly User _dummyUser = User.Create(
        Guid.Empty,
        "Account",
        "account@invalid.shopflow",
        "ACCOUNT@INVALID.SHOPFLOW",
        DateTimeOffset.UnixEpoch);
    private readonly string _dummyHash;

    public PasswordHashingService()
    {
        _dummyHash = _hasher.HashPassword(_dummyUser, Convert.ToHexString(Guid.NewGuid().ToByteArray()));
    }

    public string HashPassword(User user, string password) =>
        _hasher.HashPassword(user, password);

    public bool VerifyPassword(User? user, string password)
    {
        var target = user ?? _dummyUser;
        var hash = user?.PasswordHash ?? _dummyHash;
        var result = _hasher.VerifyHashedPassword(target, hash, password);
        return user is not null && result != PasswordVerificationResult.Failed;
    }
}
